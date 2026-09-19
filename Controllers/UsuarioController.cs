using System;
using System.IO;
using System.Threading.Tasks;
using InmobiliariaAdo.Data;
using InmobiliariaAdo.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using MySqlConnector;

namespace InmobiliariaAdo.Controllers
{
    [Authorize]
    public class UsuariosController : Controller
    {
        private readonly UsuarioRepositorio _repo;

        // Recibe el repositorio necesario para trabajar con los usuarios.
        public UsuariosController(
            UsuarioRepositorio repo)
        {
            _repo = repo;
        }

        // Muestra el listado de todos los usuarios.
        [Authorize(Policy = "EsAdmin")]
        public async Task<IActionResult> Index()
        {
            var lista = await _repo.ListarAsync();

            return View(lista);
        }

        // Muestra el formulario para registrar un nuevo usuario.
        [Authorize(Policy = "EsAdmin")]
        public IActionResult Crear()
        {
            return View();
        }

        // Guarda un nuevo usuario después de validar la contraseña y el email.
        [Authorize(Policy = "EsAdmin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Crear(
            Usuario u,
            string clavePlano)
        {
            if (string.IsNullOrWhiteSpace(clavePlano))
            {
                ModelState.AddModelError(
                    "clavePlano",
                    "La contraseña es obligatoria.");
            }

            if (!ModelState.IsValid)
                return View(u);

            try
            {
                await _repo.CrearAsync(
                    u,
                    clavePlano);

                return RedirectToAction(nameof(Index));
            }
            catch (MySqlException ex)
                when (ex.Number == 1062)
            {
                ModelState.AddModelError(
                    nameof(u.Email),
                    "Ya existe un usuario registrado con ese email.");

                return View(u);
            }
        }

        // Busca un usuario por su Id y muestra el formulario de edición.
        [Authorize(Policy = "EsAdmin")]
        public async Task<IActionResult> Editar(int id)
        {
            var u =
                await _repo.BuscarPorIdAsync(id);

            if (u == null)
                return NotFound();

            return View(u);
        }

      // Actualiza los datos generales, el avatar
        // y permite restablecer la contraseña de un usuario.
        [Authorize(Policy = "EsAdmin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Editar(
            Usuario u,
            IFormFile? avatar,
            string? eliminarAvatar,
            string? nuevaClave)
        {
            var usuarioActual =
                await _repo.BuscarPorIdAsync(u.Id);

            if (usuarioActual == null)
                return NotFound();

            // Conserva el avatar existente si no se cambia.
            u.Avatar = usuarioActual.Avatar;

            if (!string.IsNullOrEmpty(eliminarAvatar))
            {
                u.Avatar = null;
            }
            else if (avatar != null &&
                    avatar.Length > 0)
            {
                var ext =
                    Path.GetExtension(
                        avatar.FileName).ToLower();

                var fileName =
                    $"{Guid.NewGuid()}{ext}";

                var path =
                    Path.Combine(
                        "wwwroot/avatars",
                        fileName);

                using (var stream =
                    new FileStream(
                        path,
                        FileMode.Create))
                {
                    await avatar.CopyToAsync(stream);
                }

                u.Avatar = fileName;
            }

            if (!string.IsNullOrWhiteSpace(nuevaClave) &&
                nuevaClave.Length < 6)
            {
                ModelState.AddModelError(
                    "nuevaClave",
                    "La nueva contraseña debe tener al menos 6 caracteres.");
            }

            if (ModelState.IsValid)
            {
                await _repo.ActualizarAsync(u);

                // Solo cambia la contraseña si el administrador escribió una.
                if (!string.IsNullOrWhiteSpace(nuevaClave))
                {
                    await _repo.CambiarClaveAsync(
                        u.Id,
                        nuevaClave);
                }

                TempData["Msg"] =
                    "Usuario actualizado correctamente.";

                return RedirectToAction(nameof(Index));
            }

            return View(u);
        }

        // Realiza la baja lógica de un usuario.
        [Authorize(Policy = "EsAdmin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Eliminar(int id)
        {
            await _repo.EliminarAsync(id);

            return RedirectToAction(nameof(Index));
        }

        // Muestra el perfil del usuario autenticado.
        [HttpGet]
        public async Task<IActionResult> Perfil()
        {
            var email = User.Identity?.Name;

            if (email == null)
            {
                return RedirectToAction(
                    "Login",
                    "Cuenta");
            }

            var usuario =
                await _repo.BuscarPorEmailAsync(email);

            if (usuario == null)
                return NotFound();

            return View(usuario);
        }

        // Actualiza el nombre, apellido y avatar del perfil del usuario.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Perfil(
            Usuario model,
            IFormFile? avatar,
            string? eliminarAvatar)
        {
            var usuario =
                await _repo.BuscarPorIdAsync(
                    model.Id);

            if (usuario == null)
                return NotFound();

            usuario.Nombre = model.Nombre;
            usuario.Apellido = model.Apellido;

            if (!string.IsNullOrEmpty(eliminarAvatar))
            {
                usuario.Avatar = null;
            }
            else if (avatar != null &&
                     avatar.Length > 0)
            {
                var ext =
                    Path.GetExtension(
                        avatar.FileName).ToLower();

                var fileName =
                    $"{Guid.NewGuid()}{ext}";

                var path =
                    Path.Combine(
                        "wwwroot/avatars",
                        fileName);

                using (var stream =
                       new FileStream(
                           path,
                           FileMode.Create))
                {
                    await avatar.CopyToAsync(stream);
                }

                usuario.Avatar = fileName;
            }

            await _repo.ActualizarPerfilAsync(usuario);

            return RedirectToAction("Perfil");
        }

        // Permite al usuario cambiar su propia contraseña.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CambiarClavePerfil(
            string claveActual,
            string nuevaClave,
            string confirmarClave)
        {
            var email =
                User.Identity?.Name;

            if (string.IsNullOrEmpty(email))
                return Unauthorized();

            if (string.IsNullOrWhiteSpace(claveActual) ||
                string.IsNullOrWhiteSpace(nuevaClave) ||
                string.IsNullOrWhiteSpace(confirmarClave))
            {
                TempData["ErrorClave"] =
                    "Debe completar todos los campos.";

                return RedirectToAction(nameof(Perfil));
            }

            var usuario =
                await _repo.ValidarLoginAsync(
                    email,
                    claveActual);

            if (usuario == null)
            {
                TempData["ErrorClave"] =
                    "La contraseña actual no es correcta.";

                return RedirectToAction(nameof(Perfil));
            }

            if (nuevaClave != confirmarClave)
            {
                TempData["ErrorClave"] =
                    "Las contraseñas nuevas no coinciden.";

                return RedirectToAction(nameof(Perfil));
            }

            await _repo.CambiarClaveAsync(
                usuario.Id,
                nuevaClave);

            TempData["Msg"] =
                "Contraseña actualizada correctamente.";

            return RedirectToAction(nameof(Perfil));
        }

    }
}