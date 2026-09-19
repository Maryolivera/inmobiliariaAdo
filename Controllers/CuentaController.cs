using System.Security.Claims;
using InmobiliariaAdo.Data;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;

namespace InmobiliariaAdo.Controllers
{
    public class CuentaController : Controller
    {
        private readonly UsuarioRepositorio _repo;

        // Crea el repositorio de usuarios usando la configuración de la aplicación.
        public CuentaController(IConfiguration config)
        {
            _repo = new UsuarioRepositorio(config);
        }

        // Muestra el formulario de inicio de sesión.
        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }

        // Valida las credenciales y crea la sesión del usuario autenticado.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(
            string email,
            string clave)
        {
            var usuario =
                await _repo.ValidarLoginAsync(
                    email,
                    clave);

            if (usuario == null)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Credenciales inválidas");

                return View();
            }
            //Se guardan al iniciar sesion y cualquier controlador puede recuperarlas
            var claims = new List<Claim>
            {
                new Claim(
                    ClaimTypes.Name,
                    usuario.Email),

                new Claim(
                    ClaimTypes.GivenName,
                    usuario.Nombre),

                new Claim(
                    ClaimTypes.Surname,
                    usuario.Apellido),

                new Claim(
                    ClaimTypes.Role,
                    usuario.Rol)
            };

            var claimsIdentity =
                new ClaimsIdentity(
                    claims,
                    CookieAuthenticationDefaults
                        .AuthenticationScheme);

            var authProperties =
                new AuthenticationProperties
                {
                    IsPersistent = true
                };

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults
                    .AuthenticationScheme,
                new ClaimsPrincipal(claimsIdentity),
                authProperties);

            HttpContext.Session.SetString(
                "Avatar",
                usuario.Avatar ?? string.Empty);

            return RedirectToAction(
                "Index",
                "Home");
        }

        // Cierra la sesión del usuario y elimina sus datos de sesión.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(
                CookieAuthenticationDefaults
                    .AuthenticationScheme);

            HttpContext.Session.Clear();

            return RedirectToAction("Login");
        }
    }
}