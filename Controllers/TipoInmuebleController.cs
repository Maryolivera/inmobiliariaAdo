using InmobiliariaAdo.Data;
using InmobiliariaAdo.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InmobiliariaAdo.Controllers
{
    [Authorize]
    public class TipoInmuebleController : Controller
    {
        private readonly TipoInmuebleRepositorio _repo;

        // Recibe el repositorio que se utilizará para trabajar con los tipos de inmueble.
        public TipoInmuebleController(
            TipoInmuebleRepositorio repo)
        {
            _repo = repo;
        }

        // Muestra el listado de todos los tipos de inmueble.
        public async Task<IActionResult> Index()
        {
            var lista = await _repo.ListarAsync();

            return View(lista);
        }

        // Busca un tipo de inmueble por su Id y muestra sus datos.
        public async Task<IActionResult> Details(int id)
        {
            var tipo = await _repo.ObtenerPorIdAsync(id);

            if (tipo == null)
                return NotFound();

            return View(tipo);
        }

        // Muestra el formulario para registrar un nuevo tipo de inmueble.
        public IActionResult Create()
        {
            return View();
        }

        // Guarda un nuevo tipo de inmueble después de validar su nombre.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            TipoInmueble tipo)
        {
            if (!ModelState.IsValid)
                return View(tipo);

            tipo.Nombre = tipo.Nombre.Trim();

            if (await _repo.ExisteNombreAsync(tipo.Nombre))
            {
                ModelState.AddModelError(
                    nameof(TipoInmueble.Nombre),
                    "Ya existe un tipo de inmueble con ese nombre."
                );

                return View(tipo);
            }

            await _repo.CrearAsync(tipo);

            return RedirectToAction(nameof(Index));
        }

        // Busca un tipo de inmueble por su Id y muestra el formulario de edición.
        public async Task<IActionResult> Edit(int id)
        {
            var tipo = await _repo.ObtenerPorIdAsync(id);

            if (tipo == null)
                return NotFound();

            return View(tipo);
        }

        // Actualiza un tipo de inmueble después de validar su nombre.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            TipoInmueble tipo)
        {
            if (id != tipo.Id)
                return BadRequest();

            if (!ModelState.IsValid)
                return View(tipo);

            tipo.Nombre = tipo.Nombre.Trim();

            if (await _repo.ExisteNombreAsync(
                    tipo.Nombre,
                    tipo.Id))
            {
                ModelState.AddModelError(
                    nameof(TipoInmueble.Nombre),
                    "Ya existe otro tipo de inmueble con ese nombre."
                );

                return View(tipo);
            }

            var ok = await _repo.ActualizarAsync(tipo);

            if (!ok)
                return NotFound();

            return RedirectToAction(nameof(Index));
        }

        // Busca un tipo de inmueble y muestra la confirmación para eliminarlo.
        [Authorize(Policy = "EsAdmin")]
        public async Task<IActionResult> Delete(int id)
        {
            var tipo = await _repo.ObtenerPorIdAsync(id);

            if (tipo == null)
                return NotFound();

            return View(tipo);
        }

        // Elimina un tipo de inmueble si no está asociado a ningún inmueble.
        [HttpPost]
        [ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = "EsAdmin")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            if (await _repo.TieneInmueblesAsync(id))
            {
                var tipo = await _repo.ObtenerPorIdAsync(id);

                if (tipo == null)
                    return NotFound();

                ModelState.AddModelError(
                    string.Empty,
                    "No se puede eliminar este tipo de inmueble porque está siendo utilizado por uno o más inmuebles."
                );

                return View("Delete", tipo);
            }

            var ok = await _repo.EliminarAsync(id);

            if (!ok)
                return NotFound();

            return RedirectToAction(nameof(Index));
        }
    }
}