using InmobiliariaAdo.Data;
using InmobiliariaAdo.Models;
using InmobiliariaAdo.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace InmobiliariaAdo.Controllers
{
    [Authorize]
    public class PagosController : Controller
    {
        private readonly PagoRepositorio _repo;
        private readonly ContratoRepositorio _repoContratos;

        // Recibe los repositorios necesarios para trabajar con pagos y contratos.
        public PagosController(
            PagoRepositorio repo,
            ContratoRepositorio repoContratos)
        {
            _repo = repo;
            _repoContratos = repoContratos;
        }

         // Muestra el formulario para registrar un pago común o una multa.
        public async Task<IActionResult> Create(
            int contratoId,
            bool multa = false)
        {
            var contrato =
                await _repoContratos.ObtenerPorIdAsync(contratoId);

            if (contrato == null)
                return NotFound();

            var siguienteNumero =
                await _repo.ObtenerSiguienteNumeroAsync(contratoId);

            var pago = new Pago
            {
                ContratoId = contratoId,
                Numero = siguienteNumero,
                FechaPago = DateTime.Today
            };

            if (multa)
            {
                if (!contrato.TerminacionAnticipada.HasValue)
                {
                    TempData["Msg"] =
                        "El contrato no tiene una terminación anticipada.";

                    return RedirectToAction(
                        "Details",
                        "Contratos",
                        new { id = contratoId });
                }

                pago.Detalle =
                    "Multa por terminación anticipada";

                pago.Importe =
                    CalcularMulta(contrato);
            }
            else
            {
                // Un pago común siempre corresponde al alquiler mensual completo.
                pago.Detalle = "Alquiler";
                pago.Importe = contrato.MontoMensual;
            }

            ViewBag.EsMulta = multa;

            return View(pago);
        }
           // Guarda un nuevo pago y registra quién lo creó.
            [HttpPost]
            [ValidateAntiForgeryToken]
            public async Task<IActionResult> Create(
                Pago pago,
                bool multa = false)
            {
                var contrato =
                    await _repoContratos.ObtenerPorIdAsync(
                        pago.ContratoId);

                if (contrato == null)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        "El contrato indicado no existe.");

                    return View(pago);
                }

                
                // El servidor vuelve a calcularlo según el tipo de pago.
                
                ModelState.Remove(nameof(Pago.Importe));

                if (multa)
                {
                    if (!contrato.TerminacionAnticipada.HasValue)
                    {
                        ModelState.AddModelError(
                            string.Empty,
                            "El contrato no tiene una terminación anticipada.");
                    }
                    else
                    {
                        pago.Detalle =
                            "Multa por terminación anticipada";

                        pago.Importe =
                            CalcularMulta(contrato);
                    }
                }
                else
                {
                    // El pago común debe ser por el alquiler mensual completo.
                    pago.Importe =
                        contrato.MontoMensual;
                }

                pago.Numero =
                    await _repo.ObtenerSiguienteNumeroAsync(
                        pago.ContratoId);

                if (!ModelState.IsValid)
                {
                    ViewBag.EsMulta = multa;
                    return View(pago);
                }

                pago.Detalle = pago.Detalle.Trim();
                pago.Anulado = false;

                var id =
                    await _repo.CrearAsync(pago);

                var usuario =
                    ObtenerNombreUsuario();

                AuditoriaArchivo.RegistrarPago(
                    id,
                    "creado",
                    usuario);
                TempData["Msg"] =
                     $"Pago N.º {pago.Numero} registrado.";

                return RedirectToAction(
                    nameof(Index),
                    new { contratoId = pago.ContratoId });
            }

        // Busca un pago y muestra el formulario para editar su concepto.
        public async Task<IActionResult> Edit(int id)
        {
            var pago = await _repo.ObtenerPorIdAsync(id);

            if (pago == null)
                return NotFound();

            if (pago.Anulado)
            {
                TempData["Msg"] =
                    "No se puede editar un pago anulado.";

                var contratoId =
                    await _repo.ObtenerContratoIdAsync(id);

                return RedirectToAction(
                    nameof(Index),
                    new { contratoId });
            }

            return View(pago);
        }

        // Actualiza solamente el concepto de un pago que no está anulado.
           [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("Id,Detalle")] Pago pago)
        {
            if (id != pago.Id)
                return BadRequest();

            var pagoOriginal =
                await _repo.ObtenerPorIdAsync(id);

            if (pagoOriginal == null)
                return NotFound();

            if (pagoOriginal.Anulado)
            {
                TempData["Msg"] =
                    "No se puede editar un pago anulado.";

                return RedirectToAction(
                    nameof(Index),
                    new
                    {
                        contratoId = pagoOriginal.ContratoId
                    });
            }

            if (string.IsNullOrWhiteSpace(pago.Detalle))
            {
                ModelState.Clear();

                ModelState.AddModelError(
                    nameof(Pago.Detalle),
                    "El detalle es obligatorio.");

                pagoOriginal.Detalle = pago.Detalle;

                return View(pagoOriginal);
            }

            var actualizado =
                await _repo.EditarConceptoAsync(
                    id,
                    pago.Detalle.Trim());

            if (!actualizado)
                return NotFound();

            TempData["Msg"] =
                $"Pago N.º {pagoOriginal.Numero} actualizado.";

            return RedirectToAction(
                nameof(Index),
                new
                {
                    contratoId = pagoOriginal.ContratoId
                });
        }

        // Busca un pago y muestra la confirmación para anularlo.
        [Authorize(Policy = "EsAdmin")]
        public async Task<IActionResult> Delete(int id)
        {
            var pago = await _repo.ObtenerPorIdAsync(id);

            if (pago == null)
                return NotFound();

            return View(pago);
        }

       // Anula un pago y registra qué usuario realizó la operación.
        [HttpPost]
        [ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = "EsAdmin")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var pago = await _repo.ObtenerPorIdAsync(id);

            if (pago == null)
                return NotFound();

            if (pago.Anulado)
            {
                TempData["Msg"] =
                    "El pago ya se encuentra anulado.";

                return RedirectToAction(
                    nameof(Index),
                    new { contratoId = pago.ContratoId });
            }

            var ok = await _repo.AnularAsync(id);

            if (!ok)
                return NotFound();

            var usuario = ObtenerNombreUsuario();

            AuditoriaArchivo.RegistrarPago(
                id,
                "anulado",
                usuario);

            TempData["Msg"] =
                $"Pago N.º {pago.Numero} anulado.";

            return RedirectToAction(
                nameof(Index),
                new { contratoId = pago.ContratoId });
        }

        // Muestra todos los pagos correspondientes a un contrato.
        public async Task<IActionResult> Index(int contratoId)
        {
            var lista =
                await _repo.ListarPorContratoAsync(contratoId);

            ViewBag.ContratoId = contratoId;

            ViewBag.InquilinoNombre =
                await _repo.ObtenerInquilinoNombrePorContratoAsync(
                    contratoId);

            return View(lista);
        }

        // Muestra los datos de un pago junto con su información de auditoría.
        public async Task<IActionResult> Details(int id)
        {
            var pago = await _repo.ObtenerPorIdAsync(id);

            if (pago == null)
                return NotFound();

            var auditoria =
                AuditoriaArchivo.ObtenerAuditoriaPago(id);

            ViewBag.CreadoPor = auditoria.CreadoPor;
            ViewBag.FechaCreado =
                auditoria.FechaCreado?.ToString("g");

            ViewBag.AnuladoPor = auditoria.AnuladoPor;
            ViewBag.FechaAnulado =
                auditoria.FechaAnulado?.ToString("g");

            return View(pago);
        }

        // Calcula la multa según el tiempo cumplido del contrato.
        private static decimal CalcularMulta(Contrato contrato)
        {
            
            var duracionTotal =
                (contrato.FechaFin.Date -
                 contrato.FechaInicio.Date).TotalDays;

            var tiempoCumplido =
                (contrato.TerminacionAnticipada.Value.Date -
                 contrato.FechaInicio.Date).TotalDays;

            var mesesMulta =
                tiempoCumplido < duracionTotal / 2.0
                    ? 2
                    : 1;

            return mesesMulta * contrato.MontoMensual;
        }

        // Obtiene el nombre del usuario autenticado para la auditoría.
        private string ObtenerNombreUsuario()
        {
            var nombre =
                User.FindFirst(ClaimTypes.GivenName)?.Value;

            var apellido =
                User.FindFirst(ClaimTypes.Surname)?.Value;

            var nombreCompleto =
                $"{nombre} {apellido}".Trim();

            if (!string.IsNullOrWhiteSpace(nombreCompleto))
                return nombreCompleto;

            return User.Identity?.Name ?? "Desconocido";
        }
    }
}