using InmobiliariaAdo.Data;
using InmobiliariaAdo.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InmobiliariaAdo.Controllers
{
    [Authorize]
    public class PropietariosController : Controller
    {
        private readonly PropietarioRepositorio _repo;

        // Recibe el repositorio que se utilizará para acceder a los propietarios.
        public PropietariosController(PropietarioRepositorio repo)
        {
            _repo = repo;
        }

        // Muestra el listado de todos los propietarios.
       public async Task<IActionResult> Index(int pagina = 1)
        {
            const int cantidadPorPagina = 5;

            pagina = Math.Max(pagina, 1);

            var lista = await _repo.ListarPaginadoAsync(
                pagina,
                cantidadPorPagina);

            var totalRegistros = await _repo.ContarAsync();
            //cantidad total / los que se muestran por pagina 
            var totalPaginas = (int)Math.Ceiling(
                totalRegistros / (double)cantidadPorPagina);

            ViewBag.PaginaActual = pagina;
            ViewBag.TotalPaginas = totalPaginas;

            return View(lista);
        }
        // Muestra el formulario para registrar un nuevo propietario.
        public IActionResult Create()
        {
            return View();
        }

        // Guarda un nuevo propietario después de validar sus datos y su DNI.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Propietario p)
        {
            if (!ModelState.IsValid)
                return View(p);

            p.DNI = p.DNI.Trim();

            if (await _repo.ExisteDniAsync(p.DNI))
            {
                ModelState.AddModelError(
                    nameof(Propietario.DNI),
                    "Ya existe un propietario registrado con ese DNI."
                );

                return View(p);
            }

            await _repo.CrearAsync(p);

            return RedirectToAction(nameof(Index));
        }

        // Busca un propietario por su Id y muestra el formulario de edición.
        public async Task<IActionResult> Edit(int id)
        {
            var p = await _repo.ObtenerPorIdAsync(id);

            if (p == null)
                return NotFound();

            return View(p);
        }

        // Actualiza los datos de un propietario después de validar su DNI.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Propietario p)
        {
            if (id != p.Id)
                return BadRequest();

            if (!ModelState.IsValid)
                return View(p);

            p.DNI = p.DNI.Trim();

            if (await _repo.ExisteDniAsync(p.DNI, p.Id))
            {
                ModelState.AddModelError(
                    nameof(Propietario.DNI),
                    "Ya existe otro propietario registrado con ese DNI."
                );

                return View(p);
            }

            var ok = await _repo.ActualizarAsync(p);

            if (!ok)
                return NotFound();

            return RedirectToAction(nameof(Index));
        }

        // Busca un propietario y muestra la confirmación para eliminarlo.
        [Authorize(Policy = "EsAdmin")]
        public async Task<IActionResult> Delete(int id)
        {
            var p = await _repo.ObtenerPorIdAsync(id);

            if (p == null)
                return NotFound();

            return View(p);
        }

        // Elimina un propietario si no tiene inmuebles asociados.
        [HttpPost]
        [ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = "EsAdmin")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            if (await _repo.TieneInmueblesAsync(id))
            {
                var propietario = await _repo.ObtenerPorIdAsync(id);

                if (propietario == null)
                    return NotFound();

                ModelState.AddModelError(
                    string.Empty,
                    "No se puede eliminar este propietario porque tiene inmuebles asociados."
                );

                return View("Delete", propietario);
            }

            var ok = await _repo.EliminarAsync(id);

            if (!ok)
                return NotFound();

            return RedirectToAction(nameof(Index));
        }

        // Busca un propietario por su Id y muestra todos sus datos.
        public async Task<IActionResult> Details(int id)
        {
            var propietario = await _repo.ObtenerPorIdAsync(id);

            if (propietario == null)
                return NotFound();

            return View(propietario);
        }
    }
}