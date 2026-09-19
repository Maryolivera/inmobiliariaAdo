using System.Diagnostics;
using InmobiliariaAdo.Data;
using InmobiliariaAdo.Models;
using Microsoft.AspNetCore.Mvc;

namespace InmobiliariaAdo.Controllers
{
    public class HomeController : Controller
    {
        private readonly InmuebleRepositorio _repoInmuebles;

        public HomeController(
            InmuebleRepositorio repoInmuebles)
        {
            _repoInmuebles = repoInmuebles;
        }

        // Muestra la página principal con los inmuebles disponibles actualmente.
        public async Task<IActionResult> Index()
        {
            var disponibles =
                await _repoInmuebles.ListarDisponiblesHoyAsync();

            ViewBag.DisponiblesHoy = disponibles.Count;

            return View(disponibles);
        }

        // Muestra la página de privacidad.
        public IActionResult Privacy()
        {
            return View();
        }

        // Muestra la página general de errores de la aplicación.
        [ResponseCache(
            Duration = 0,
            Location = ResponseCacheLocation.None,
            NoStore = true)]
        public IActionResult Error()
        {
            var modelo = new ErrorViewModel
            {
                RequestId =
                    Activity.Current?.Id
                    ?? HttpContext.TraceIdentifier
            };

            return View(modelo);
        }
    }
}