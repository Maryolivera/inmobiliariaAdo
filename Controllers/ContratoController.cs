using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using InmobiliariaAdo.Data;
using InmobiliariaAdo.Models;
using InmobiliariaAdo.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace InmobiliariaAdo.Controllers
{
    [Authorize]
    public class ContratosController : Controller
    {
        private readonly ContratoRepositorio _repo;
        private readonly InmuebleRepositorio _repoInmuebles;
        private readonly InquilinoRepositorio _repoInquilinos;
        private readonly PagoRepositorio _repoPagos;

        // Recibe los repositorios necesarios para trabajar con contratos, inmuebles, inquilinos y pagos.
        public ContratosController(
            ContratoRepositorio repo,
            InmuebleRepositorio repoInmuebles,
            InquilinoRepositorio repoInquilinos,
            PagoRepositorio repoPagos)
        {
            _repo = repo;
            _repoInmuebles = repoInmuebles;
            _repoInquilinos = repoInquilinos;
            _repoPagos = repoPagos;
        }

        // Muestra el listado de todos los contratos.
        public async Task<IActionResult> Index()
        {
            ViewBag.FiltroActual = "Todos";

            var lista = await _repo.ListarAsync();

            return View(lista);
        }

        // Muestra los contratos correspondientes al inmueble seleccionado.
        public async Task<IActionResult> PorInmueble(
            int? inmuebleId)
        {
            var inmuebles =
                await _repoInmuebles.ListarAsync();
            //crea el deplegable
            ViewBag.Inmuebles = new SelectList(
                inmuebles,
                "Id",
                "Direccion",
                inmuebleId);

            var contratos = new List<Contrato>();
            //si elparametro tiene un valor y es mayor que cero entonces realiza la busqueda
            if (inmuebleId.HasValue &&
                inmuebleId.Value > 0)
            {
                contratos =
                    await _repo.ListarPorInmuebleAsync(
                        inmuebleId.Value);

                var inmuebleSeleccionado =
                    inmuebles.FirstOrDefault(
                        x => x.Id == inmuebleId.Value);

                ViewBag.InmuebleSeleccionado =
                    inmuebleSeleccionado?.Direccion;
            }

            ViewBag.InmuebleId = inmuebleId;

            return View(contratos);
        }

        // Muestra los datos del contrato, la multa, los meses adeudados y su auditoría.
        public async Task<IActionResult> Details(int id)
        {
            var contrato =
                await _repo.ObtenerPorIdAsync(id);

            if (contrato == null)
                return NotFound();

            if (contrato.TerminacionAnticipada.HasValue)
            {
                var fechaTerminacion =
                    contrato.TerminacionAnticipada.Value.Date;

                var resultado = CalcularMulta(
                    contrato,
                    fechaTerminacion);

                ViewBag.MesesMulta = resultado.MesesMulta;
                ViewBag.MontoMulta = resultado.MontoMulta;

                ViewBag.MultaCargada =
                    await _repoPagos.ExisteMultaAsync(id);

                var mesesExigibles =
                    CalcularMesesExigibles(
                        contrato.FechaInicio,
                        fechaTerminacion);

                var pagosAlquilerValidos =
                    await _repoPagos
                        .ContarPagosAlquilerValidosAsync(id);

                var mesesAdeudados = Math.Max(
                    0,
                    mesesExigibles - pagosAlquilerValidos);

                ViewBag.MesesExigibles = mesesExigibles;
                ViewBag.PagosAlquilerValidos =
                    pagosAlquilerValidos;
                ViewBag.MesesAdeudados = mesesAdeudados;
            }

            if (User.IsInRole("Administrador"))
            {
                var auditoria =
                    AuditoriaArchivo
                        .ObtenerAuditoriaContrato(id);

                ViewBag.CreadoPor = auditoria.CreadoPor;
                ViewBag.FechaCreado =
                    auditoria.FechaCreado?.ToString("g");

                ViewBag.TerminadoPor =
                    auditoria.TerminadoPor;
                ViewBag.FechaTerminado =
                    auditoria.FechaTerminado?.ToString("g");
            }

            return View(contrato);
        }

        // Calcula cuántos meses de alquiler eran exigibles hasta la fecha indicada.
        private static int CalcularMesesExigibles(
            DateTime fechaInicio,
            DateTime fechaCorte)
        {
            if (fechaCorte.Date < fechaInicio.Date)
                return 0;

            var cantidad = 0;

            while (fechaInicio.Date
                .AddMonths(cantidad) <= fechaCorte.Date)
            {
                cantidad++;
            }

            return cantidad;
        }

        // Muestra el formulario para registrar un nuevo contrato.
        public async Task<IActionResult> Create()
        {
            await CargarCombosAsync();
            return View(new Contrato());
          
        }

        // Guarda un nuevo contrato después de validar las fechas y evitar solapamientos.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            Contrato contrato)
        {
            if (!ModelState.IsValid)
            {
                await CargarCombosAsync(
                    contrato.InmuebleId,
                    contrato.InquilinoId);

                return View(contrato);
            }

            if (contrato.FechaInicio.Date >=
                contrato.FechaFin.Date)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "La fecha de inicio debe ser anterior a la fecha de finalización.");

                await CargarCombosAsync(
                    contrato.InmuebleId,
                    contrato.InquilinoId);

                return View(contrato);
            }

            var inmueble =
                await _repoInmuebles.ObtenerPorIdAsync(
                    contrato.InmuebleId);

            if (inmueble == null)
            {
                ModelState.AddModelError(
                    nameof(Contrato.InmuebleId),
                    "El inmueble seleccionado no existe.");

                await CargarCombosAsync(
                    contrato.InmuebleId,
                    contrato.InquilinoId);

                return View(contrato);
            }

            if (inmueble.Suspendido)
            {
                ModelState.AddModelError(
                    nameof(Contrato.InmuebleId),
                    "No se puede crear un contrato para un inmueble suspendido.");

                await CargarCombosAsync(
                    contrato.InmuebleId,
                    contrato.InquilinoId);

                return View(contrato);
            }

            var inquilino =
                await _repoInquilinos.ObtenerPorIdAsync(
                    contrato.InquilinoId);

            if (inquilino == null)
            {
                ModelState.AddModelError(
                    nameof(Contrato.InquilinoId),
                    "El inquilino seleccionado no existe.");

                await CargarCombosAsync(
                    contrato.InmuebleId,
                    contrato.InquilinoId);

                return View(contrato);
            }

            var existeSolape =
                await _repo.ExisteSolapeAsync(
                    contrato.InmuebleId,
                    contrato.FechaInicio.Date,
                    contrato.FechaFin.Date);

            if (existeSolape)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "El inmueble está ocupado durante las fechas seleccionadas.");

                await CargarCombosAsync(
                    contrato.InmuebleId,
                    contrato.InquilinoId);

                return View(contrato);
            }

            contrato.TerminacionAnticipada = null;

            var id = await _repo.CrearAsync(contrato);

            var usuario = ObtenerNombreUsuario();

            AuditoriaArchivo.RegistrarContrato(
                id,
                "creado",
                usuario);

            TempData["Msg"] =
                "Contrato creado correctamente.";

            return RedirectToAction(nameof(Index));
        }

        // Busca un contrato por su Id y muestra el formulario de edición.
        public async Task<IActionResult> Edit(int id)
        {
            var contrato =
                await _repo.ObtenerPorIdAsync(id);

            if (contrato == null)
                return NotFound();

            await CargarCombosAsync(
                contrato.InmuebleId,
                contrato.InquilinoId);

            return View(contrato);
        }

        // Actualiza un contrato después de validar las fechas y evitar solapamientos.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            Contrato contrato)
        {
            if (id != contrato.Id)
                return BadRequest();

            if (!ModelState.IsValid)
            {
                await CargarCombosAsync(
                    contrato.InmuebleId,
                    contrato.InquilinoId);

                return View(contrato);
            }

            var contratoOriginal =
                await _repo.ObtenerPorIdAsync(id);

            if (contratoOriginal == null)
                return NotFound();

            if (contrato.FechaInicio.Date >=
                contrato.FechaFin.Date)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "La fecha de inicio debe ser anterior a la fecha de finalización.");

                await CargarCombosAsync(
                    contrato.InmuebleId,
                    contrato.InquilinoId);

                return View(contrato);
            }

            var inmueble =
                await _repoInmuebles.ObtenerPorIdAsync(
                    contrato.InmuebleId);

            if (inmueble == null)
            {
                ModelState.AddModelError(
                    nameof(Contrato.InmuebleId),
                    "El inmueble seleccionado no existe.");

                await CargarCombosAsync(
                    contrato.InmuebleId,
                    contrato.InquilinoId);

                return View(contrato);
            }

            if (inmueble.Suspendido &&
                contratoOriginal.InmuebleId !=
                contrato.InmuebleId)
            {
                ModelState.AddModelError(
                    nameof(Contrato.InmuebleId),
                    "No se puede cambiar el contrato a un inmueble suspendido.");

                await CargarCombosAsync(
                    contrato.InmuebleId,
                    contrato.InquilinoId);

                return View(contrato);
            }

            var inquilino =
                await _repoInquilinos.ObtenerPorIdAsync(
                    contrato.InquilinoId);

            if (inquilino == null)
            {
                ModelState.AddModelError(
                    nameof(Contrato.InquilinoId),
                    "El inquilino seleccionado no existe.");

                await CargarCombosAsync(
                    contrato.InmuebleId,
                    contrato.InquilinoId);

                return View(contrato);
            }

            var existeSolape =
                await _repo.ExisteSolapeAsync(
                    contrato.InmuebleId,
                    contrato.FechaInicio.Date,
                    contrato.FechaFin.Date,
                    contrato.Id);

            if (existeSolape)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "El inmueble está ocupado durante las fechas seleccionadas.");

                await CargarCombosAsync(
                    contrato.InmuebleId,
                    contrato.InquilinoId);

                return View(contrato);
            }

            contrato.TerminacionAnticipada =
                contratoOriginal.TerminacionAnticipada;

            var actualizado =
                await _repo.ActualizarAsync(contrato);

            if (!actualizado)
                return NotFound();

            TempData["Msg"] =
                "Contrato actualizado correctamente.";

            return RedirectToAction(nameof(Index));
        }

        // Busca un contrato y muestra la confirmación para eliminarlo.
        [Authorize(Policy = "EsAdmin")]
        public async Task<IActionResult> Delete(int id)
        {
            var contrato =
                await _repo.ObtenerPorIdAsync(id);

            if (contrato == null)
                return NotFound();

            return View(contrato);
        }

        // Elimina un contrato si no tiene pagos asociados.
        [HttpPost]
        [ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = "EsAdmin")]
        public async Task<IActionResult> DeleteConfirmed(
            int id)
        {
            var contrato =
                await _repo.ObtenerPorIdAsync(id);

            if (contrato == null)
                return NotFound();

            if (await _repo.TienePagosAsync(id))
            {
                ModelState.AddModelError(
                    string.Empty,
                    "No se puede eliminar este contrato porque tiene pagos asociados.");

                return View("Delete", contrato);
            }

            var eliminado =
                await _repo.EliminarAsync(id);

            if (!eliminado)
                return NotFound();

            TempData["Msg"] =
                "Contrato eliminado correctamente.";

            return RedirectToAction(nameof(Index));
        }

        // Busca un contrato y muestra el formulario para terminarlo anticipadamente.
        public async Task<IActionResult> Terminar(int id)
        {
            var contrato =
                await _repo.ObtenerPorIdAsync(id);

            if (contrato == null)
                return NotFound();

            return View(contrato);
        }

        // Registra la terminación anticipada del contrato y calcula la multa.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Terminar(
            int id,
            DateTime fechaEfectiva)
        {
            var contrato =
                await _repo.ObtenerPorIdAsync(id);

            if (contrato == null)
                return NotFound();

            if (contrato.TerminacionAnticipada.HasValue)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Este contrato ya fue terminado anticipadamente.");

                return View("Terminar", contrato);
            }

            if (fechaEfectiva.Date <
                    contrato.FechaInicio.Date ||
                fechaEfectiva.Date >=
                    contrato.FechaFin.Date)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "La fecha efectiva debe estar comprendida entre el inicio y la fecha de finalización original.");

                return View("Terminar", contrato);
            }

            var resultado =
                CalcularMulta(
                    contrato,
                    fechaEfectiva.Date);

            var terminado =
                await _repo.TerminarAnticipadoAsync(
                    id,
                    fechaEfectiva.Date);

            if (!terminado)
                return NotFound();

            var usuario = ObtenerNombreUsuario();

            AuditoriaArchivo.RegistrarContrato(
                id,
                "terminado",
                usuario);

            TempData["Msg"] =
                $"Contrato terminado. Multa sugerida: " +
                $"{resultado.MesesMulta} mes(es), " +
                $"por un total de ${resultado.MontoMulta:N2}.";

            return RedirectToAction(
                nameof(Details),
                new { id });
        }
     // Muestra el formulario para renovar un contrato vigente.
    // Verifica si el contrato puede renovarse antes de mostrar el formulario.
    [HttpGet]
    public async Task<IActionResult> Renovar(int id)
    {
        var contrato =
            await _repo.ObtenerPorIdAsync(id);

        if (contrato == null)
            return NotFound();

        var inmueble =
            await _repoInmuebles.ObtenerPorIdAsync(
                contrato.InmuebleId);

        if (inmueble == null)
            return NotFound();

        // Por defecto no se permite mostrar el formulario.
        ViewBag.PuedeRenovar = false;

        // No permite renovar un inmueble suspendido.
        if (inmueble.Suspendido)
        {
            ViewBag.ErrorRenovacion =
                "No se puede renovar el contrato porque el inmueble está suspendido.";

            return View(contrato);
        }

        var hoy = DateTime.Today;

        // No permite renovar un contrato que todavía no comenzó.
        if (contrato.FechaInicio.Date > hoy)
        {
            ViewBag.ErrorRenovacion =
                "No se puede renovar un contrato que todavía no comenzó.";

            return View(contrato);
        }

        // No permite renovar un contrato ya vencido.
        if (contrato.FechaFin.Date < hoy)
        {
            ViewBag.ErrorRenovacion =
                "No se puede renovar porque el contrato ya no está vigente.";

            return View(contrato);
        }

        // El contrato está vigente y el inmueble no está suspendido.
        ViewBag.PuedeRenovar = true;

        return View(contrato);
    }

         // Genera una renovación con nuevas fechas y un nuevo monto mensual.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Renovar(
        int id,
        DateTime nuevoInicio,
        DateTime nuevoFin,
        decimal nuevoMonto)
    {
    var contratoOriginal =
        await _repo.ObtenerPorIdAsync(id);

    if (contratoOriginal == null)
        return NotFound();

        // Permite que la vista vuelva a mostrar el formulario
        // y los errores de validación del POST.
        ViewBag.PuedeRenovar = true;

    // No permite renovar un contrato que todavía no comenzó.
    if (contratoOriginal.FechaInicio.Date > DateTime.Today)
    {
        ModelState.AddModelError(
            string.Empty,
            "No se puede renovar un contrato que todavía no comenzó.");

        return View(contratoOriginal);
    }

        // Verifica que la nueva fecha de inicio sea anterior a la fecha de fin.
        if (nuevoInicio.Date >= nuevoFin.Date)
        {
            ModelState.AddModelError(
                string.Empty,
                "La fecha de inicio debe ser anterior a la fecha de finalización.");

            return View(contratoOriginal);
        }

        // La renovación debe comenzar después de que termine el contrato original.
        if (nuevoInicio.Date <= contratoOriginal.FechaFin.Date)
        {
            ModelState.AddModelError(
                string.Empty,
                "La renovación debe comenzar después de la fecha de finalización del contrato actual.");

            return View(contratoOriginal);
        }

        // Verifica que el nuevo monto sea válido.
        if (nuevoMonto <= 0)
        {
            ModelState.AddModelError(
                string.Empty,
                "El monto mensual debe ser mayor que cero.");

            return View(contratoOriginal);
        }

        var inmueble =
            await _repoInmuebles.ObtenerPorIdAsync(
                contratoOriginal.InmuebleId);

        if (inmueble == null)
            return NotFound();

        // No permite renovar contratos de inmuebles suspendidos.
        if (inmueble.Suspendido)
        {
            ModelState.AddModelError(
                string.Empty,
                "No se puede renovar el contrato porque el inmueble está suspendido.");

            return View(contratoOriginal);
        }

        // Verifica que no exista otro contrato para el inmueble
        // durante las nuevas fechas seleccionadas.
        var existeSolape =
            await _repo.ExisteSolapeAsync(
                contratoOriginal.InmuebleId,
                nuevoInicio.Date,
                nuevoFin.Date);

        if (existeSolape)
        {
            ModelState.AddModelError(
                string.Empty,
                "No se puede renovar porque el inmueble ya está alquilado durante las fechas seleccionadas.");

            return View(contratoOriginal);
        }

        // Crea un nuevo contrato con los datos de la renovación.
        var nuevoId =
            await _repo.RenovarAsync(
                id,
                nuevoInicio.Date,
                nuevoFin.Date,
                nuevoMonto);

        if (nuevoId == 0)
            return NotFound();

        var usuario = ObtenerNombreUsuario();

        AuditoriaArchivo.RegistrarContrato(
            nuevoId,
            "creado",
            usuario);

        TempData["Msg"] =
            "Contrato renovado correctamente.";

        return RedirectToAction(nameof(Index));
    }

        // Muestra únicamente los contratos que están vigentes en la fecha actual.
        public async Task<IActionResult> Vigentes()
        {
            ViewBag.FiltroActual = "Vigentes";
            ViewBag.MensajeFiltro =
                "Contratos vigentes hoy.";

            var lista =
                await _repo.ListarVigentesAsync(
                    DateTime.Today);

            return View("Index", lista);
        }

        // Muestra los contratos que terminan dentro del plazo seleccionado.
        public async Task<IActionResult> TerminanEn(
            int dias = 30)
        {
            int minimo;
            int maximo;

            switch (dias)
            {
                case 60:
                    minimo = 31;
                    maximo = 60;
                    break;

                case 90:
                    minimo = 61;
                    maximo = 90;
                    break;

                default:
                    dias = 30;
                    minimo = 0;
                    maximo = 30;
                    break;
            }

            var lista =
                await _repo.ListarQueTerminanEnRangoAsync(
                    minimo,
                    maximo);

            ViewBag.FiltroActual = dias.ToString();

            if (dias == 30)
            {
                ViewBag.MensajeFiltro =
                    "Contratos que terminan en 30 días o menos.";
            }
            else
            {
                ViewBag.MensajeFiltro =
                    $"Contratos que terminan entre {minimo} y {maximo} días.";
            }

            return View("Index", lista);
        }

        // Carga los inmuebles y los inquilinos en los desplegables.
        private async Task CargarCombosAsync(
            int? inmuebleSeleccionado = null,
            int? inquilinoSeleccionado = null)
        {
            var inmuebles =
                await _repoInmuebles.ListarAsync();

            ViewBag.Inmuebles = inmuebles
                .Where(i =>
                    !i.Suspendido ||
                    i.Id == inmuebleSeleccionado)
                .Select(i => new SelectListItem
                {
                    Value = i.Id.ToString(),
                    Text = i.Direccion,
                    Selected =
                        i.Id == inmuebleSeleccionado
                })
                .OrderBy(i => i.Text)
                .ToList();

            var inquilinos =
                await _repoInquilinos.ListarAsync();

            ViewBag.Inquilinos = inquilinos
                .Select(i => new SelectListItem
                {
                    Value = i.Id.ToString(),
                    Text = $"{i.Apellido}, {i.Nombre}",
                    Selected =
                        i.Id == inquilinoSeleccionado
                })
                .OrderBy(i => i.Text)
                .ToList();
        }

        // Obtiene el nombre del usuario autenticado para la auditoría.
        private string ObtenerNombreUsuario()
        {
            var nombre =
                User.FindFirst(
                    ClaimTypes.GivenName)?.Value;

            var apellido =
                User.FindFirst(
                    ClaimTypes.Surname)?.Value;

            var nombreCompleto =
                $"{nombre} {apellido}".Trim();

            if (!string.IsNullOrWhiteSpace(
                    nombreCompleto))
            {
                return nombreCompleto;
            }

            return User.Identity?.Name ??
                "Desconocido";
        }

        // Calcula la cantidad de meses y el importe de la multa por terminación anticipada.
        private static (
            int MesesMulta,
            decimal MontoMulta) CalcularMulta(
            Contrato contrato,
            DateTime fechaTerminacion)
        {
            var duracionTotal =
                (contrato.FechaFin.Date -
                 contrato.FechaInicio.Date).TotalDays;

            var tiempoCumplido =
                (fechaTerminacion.Date -
                 contrato.FechaInicio.Date).TotalDays;

            var mesesMulta =
                tiempoCumplido < duracionTotal / 2.0
                    ? 2
                    : 1;

            var montoMulta =
                mesesMulta * contrato.MontoMensual;

            return (mesesMulta, montoMulta);
        }
    }
}