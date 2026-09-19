using InmobiliariaAdo.Data;
using InmobiliariaAdo.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace InmobiliariaAdo.Controllers
{
    [Authorize]
    public class InmueblesController : Controller
    {
        private readonly InmuebleRepositorio _repo;
        private readonly PropietarioRepositorio _repoPropietario;
        private readonly TipoInmuebleRepositorio _repoTipo;

        // Recibe los repositorios necesarios para trabajar con inmuebles, propietarios y tipos.
        public InmueblesController(
            InmuebleRepositorio repo,
            PropietarioRepositorio repoPropietario,
            TipoInmuebleRepositorio repoTipo)
        {
            _repo = repo;
            _repoPropietario = repoPropietario;
            _repoTipo = repoTipo;
        }

        // Muestra el listado de inmuebles y permite filtrarlos por estado.
        public async Task<IActionResult> Index(string? estado)
        {
            var lista = await _repo.ListarAsync();

            var estadosPermitidos = new[]
            {
                "Disponible",
                "Alquilado",
                "Suspendido"
            };
             //Si el usuario envio un estado y ese estado esta permitido
            if (!string.IsNullOrWhiteSpace(estado) &&
                estadosPermitidos.Contains(estado))
            {
                lista = lista
                    .Where(x => x.Estado == estado)
                    .ToList();

                ViewBag.EstadoActual = estado;
            }
            else
            {
                ViewBag.EstadoActual = "Todos";
            }

            return View(lista);
        }

        // Muestra los inmuebles pertenecientes al propietario seleccionado.
        public async Task<IActionResult> PorPropietario(
            int propietarioId = 0)
        {
            var propietarios =
                await _repoPropietario.ListarAsync();

            var opcionesPropietarios =
                propietarios.Select(p => new
                {
                    p.Id,
                    NombreCompleto =
                        $"{p.Apellido}, {p.Nombre}"
                });

            ViewBag.Propietarios = new SelectList(
                opcionesPropietarios,
                "Id",
                "NombreCompleto",
                propietarioId == 0
                    ? null
                    : propietarioId);

            ViewBag.PropietarioId = propietarioId;

            var lista = new List<Inmueble>();

            if (propietarioId > 0)
            {
                var todos =
                    await _repo.ListarAsync();

                lista = todos
                    .Where(i =>
                        i.PropietarioId == propietarioId)
                    .ToList();

                var propietarioSeleccionado =
                    propietarios.FirstOrDefault(
                        p => p.Id == propietarioId);

                if (propietarioSeleccionado != null)
                {
                    ViewBag.PropietarioSeleccionado =
                        $"{propietarioSeleccionado.Apellido}, " +
                        $"{propietarioSeleccionado.Nombre}";
                }
            }

            return View(lista);
        }

        // Busca un inmueble por su Id y muestra todos sus datos.
        public async Task<IActionResult> Details(int id)
        {
            var inmueble = await _repo.ObtenerPorIdAsync(id);

            if (inmueble == null)
                return NotFound();

            return View(inmueble);
        }

        // Muestra el formulario para registrar un nuevo inmueble.
        public async Task<IActionResult> Create()
        {
            //carga propietarios y tipo de inmuebles
            await CargarCombosAsync();

            return View();
        }

        // Guarda un nuevo inmueble después de validar sus datos.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Inmueble inmueble)
        {
            if (!ModelState.IsValid)
            {
                await CargarCombosAsync(
                    inmueble.PropietarioId,
                    inmueble.TipoId);

                return View(inmueble);
            }

            inmueble.Direccion = inmueble.Direccion.Trim();
            inmueble.Uso = inmueble.Uso.Trim();

            await _repo.CrearAsync(inmueble);

            return RedirectToAction(nameof(Index));
        }

        // Busca un inmueble por su Id y muestra el formulario de edición.
        public async Task<IActionResult> Edit(int id)
        {
            var inmueble = await _repo.ObtenerPorIdAsync(id);

            if (inmueble == null)
                return NotFound();

            await CargarCombosAsync(
                inmueble.PropietarioId,
                inmueble.TipoId);

            return View(inmueble);
        }

        // Actualiza los datos de un inmueble después de validarlos.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            Inmueble inmueble)
        {
            if (id != inmueble.Id)
                return BadRequest();

            if (!ModelState.IsValid)
            {
                await CargarCombosAsync(
                    inmueble.PropietarioId,
                    inmueble.TipoId);

                return View(inmueble);
            }

            inmueble.Direccion = inmueble.Direccion.Trim();
            inmueble.Uso = inmueble.Uso.Trim();

            var actualizado = await _repo.ActualizarAsync(inmueble);

            if (!actualizado)
                return NotFound();

            return RedirectToAction(nameof(Index));
        }

        // Busca un inmueble y muestra la confirmación para eliminarlo.
        [Authorize(Policy = "EsAdmin")]
        public async Task<IActionResult> Delete(int id)
        {
            var inmueble = await _repo.ObtenerPorIdAsync(id);

            if (inmueble == null)
                return NotFound();

            return View(inmueble);
        }

        // Elimina un inmueble si no tiene contratos asociados.
        [HttpPost]
        [ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = "EsAdmin")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var inmueble = await _repo.ObtenerPorIdAsync(id);

            if (inmueble == null)
                return NotFound();

            if (await _repo.TieneContratosAsync(id))
            {
                ModelState.AddModelError(
                    string.Empty,
                    "No se puede eliminar este inmueble porque tiene contratos asociados."
                );

                return View("Delete", inmueble);
            }

            var eliminado = await _repo.EliminarAsync(id);

            if (!eliminado)
                return NotFound();

            return RedirectToAction(nameof(Index));
        }

        // Muestra el formulario para buscar inmuebles libres entre dos fechas.
        [HttpGet]
        public IActionResult Libres()
        {
            return View();
        }

        // Busca los inmuebles disponibles dentro del período indicado.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Libres(
            DateTime inicio,
            DateTime fin)
        {
            if (!ModelState.IsValid)
                return View();

            if (inicio.Date > fin.Date)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "La fecha de inicio no puede ser posterior a la fecha de finalización."
                );

                return View();
            }

            var lista = await _repo.ListarLibresEntreFechasAsync(
                inicio.Date,
                fin.Date);

            ViewBag.FechaInicio = inicio.ToShortDateString();
            ViewBag.FechaFin = fin.ToShortDateString();

            return View("LibresResultado", lista);
        }

        // Carga los propietarios y tipos de inmueble en los desplegables.
        private async Task CargarCombosAsync(
            int? propietarioSeleccionado = null,
            int? tipoSeleccionado = null)
        {
            var propietarios = await _repoPropietario.ListarAsync();

            ViewBag.Propietarios = propietarios
            //convierte a cada propietario en una opcion
                .Select(p => new SelectListItem
                {
                    Value = p.Id.ToString(),
                    Text = $"{p.Apellido}, {p.Nombre}",
                    Selected = propietarioSeleccionado == p.Id
                })
                //ordena y convierte en lista
                .OrderBy(p => p.Text)
                .ToList();

            var tipos = await _repoTipo.ListarAsync();

            ViewBag.Tipos = tipos
                .Select(t => new SelectListItem
                {
                    Value = t.Id.ToString(),
                    Text = t.Nombre,
                    Selected = tipoSeleccionado == t.Id
                })
                .OrderBy(t => t.Text)
                .ToList();
        }
    }
}