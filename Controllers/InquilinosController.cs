using InmobiliariaAdo.Data;
using InmobiliariaAdo.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InmobiliariaAdo.Controllers
{
    [Authorize]
    public class InquilinosController : Controller
    {
        private readonly InquilinoRepositorio _repo;

        // Recibe el repositorio que se utilizará para acceder a los inquilinos.
        public InquilinosController(InquilinoRepositorio repo)
        {
            _repo = repo;
        }

        // Muestra el listado de todos los inquilinos.
        public async Task<IActionResult> Index()
        {
            var lista = await _repo.ListarAsync();

            return View(lista);
        }

        // Muestra el formulario para registrar un nuevo inquilino.
        public IActionResult Create()
        {
            return View();
        }

        // Guarda un nuevo inquilino después de validar sus datos y su DNI.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Inquilino inquilino)
        {
            if (!ModelState.IsValid)
                return View(inquilino);

            inquilino.DNI = inquilino.DNI.Trim();

            if (await _repo.ExisteDniAsync(inquilino.DNI))
            {
                ModelState.AddModelError(
                    nameof(Inquilino.DNI),
                    "Ya existe un inquilino registrado con ese DNI."
                );

                return View(inquilino);
            }

            await _repo.CrearAsync(inquilino);

            return RedirectToAction(nameof(Index));
        }

        // Busca un inquilino por su Id y muestra el formulario de edición.
        public async Task<IActionResult> Edit(int id)
        {
            var inquilino = await _repo.ObtenerPorIdAsync(id);

            if (inquilino == null)
                return NotFound();

            return View(inquilino);
        }

        // Actualiza los datos de un inquilino después de validar su DNI.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Inquilino inquilino)
        {
            if (id != inquilino.Id)
                return BadRequest();

            if (!ModelState.IsValid)
                return View(inquilino);

            inquilino.DNI = inquilino.DNI.Trim();

            if (await _repo.ExisteDniAsync(inquilino.DNI, inquilino.Id))
            {
                ModelState.AddModelError(
                    nameof(Inquilino.DNI),
                    "Ya existe otro inquilino registrado con ese DNI."
                );

                return View(inquilino);
            }

            var ok = await _repo.ActualizarAsync(inquilino);

            if (!ok)
                return NotFound();

            return RedirectToAction(nameof(Index));
        }

        // Busca un inquilino y muestra la confirmación para eliminarlo.
        [Authorize(Policy = "EsAdmin")]
        public async Task<IActionResult> Delete(int id)
        {
            var inquilino = await _repo.ObtenerPorIdAsync(id);

            if (inquilino == null)
                return NotFound();

            return View(inquilino);
        }

        // Elimina un inquilino si no tiene contratos asociados.
        [HttpPost]
        [ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = "EsAdmin")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            if (await _repo.TieneContratosAsync(id))
            {
                var inquilino = await _repo.ObtenerPorIdAsync(id);

                if (inquilino == null)
                    return NotFound();

                ModelState.AddModelError(
                    string.Empty,
                    "No se puede eliminar este inquilino porque tiene contratos asociados."
                );

                return View("Delete", inquilino);
            }

            var ok = await _repo.EliminarAsync(id);

            if (!ok)
                return NotFound();

            return RedirectToAction(nameof(Index));
        }

        // Busca un inquilino por su Id y muestra todos sus datos.
        public async Task<IActionResult> Details(int id)
        {
            var inquilino= await _repo.ObtenerPorIdAsync(id);

            if (inquilino == null)
                return NotFound();

            return View(inquilino);
        }
    }
}