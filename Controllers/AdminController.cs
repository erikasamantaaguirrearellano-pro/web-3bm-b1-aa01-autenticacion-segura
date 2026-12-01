using AutenticacionSegura.Models;
using AutenticacionSegura.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AutenticacionSegura.Controllers
{
    [Authorize(Roles = "Administrador")]
    public class AdminController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;

        public AdminController(
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager)
        {
            _userManager = userManager;
            _roleManager = roleManager;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            return View("Usuarios", await ObtenerUsuariosAsync());
        }

        [HttpGet]
        public async Task<IActionResult> Usuarios()
        {
            return View("Usuarios", await ObtenerUsuariosAsync());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CambiarRol(string id, string nuevoRol)
        {
            if (string.IsNullOrWhiteSpace(id) || (nuevoRol != "Administrador" && nuevoRol != "Cliente"))
            {
                TempData["ErrorAdmin"] = "Rol o usuario no válido.";
                return RedirectToAction(nameof(Usuarios));
            }

            if (!await _roleManager.RoleExistsAsync(nuevoRol))
            {
                await _roleManager.CreateAsync(new IdentityRole(nuevoRol));
            }

            var user = await _userManager.FindByIdAsync(id);
            if (user == null)
            {
                TempData["ErrorAdmin"] = "Usuario no encontrado.";
                return RedirectToAction(nameof(Usuarios));
            }

            var rolesActuales = (await _userManager.GetRolesAsync(user)).ToList();

            if (rolesActuales.Contains("Administrador") && nuevoRol != "Administrador")
            {
                var admins = await _userManager.GetUsersInRoleAsync("Administrador");
                var adminsActivos = admins.Where(a => a.EstaActivo).ToList();
                if (adminsActivos.Count <= 1 && adminsActivos.Any(a => a.Id == user.Id))
                {
                    TempData["ErrorAdmin"] = "No se puede quitar el rol al único Administrador activo del sistema.";
                    return RedirectToAction(nameof(Usuarios));
                }
            }

            if (rolesActuales.Count > 0)
            {
                await _userManager.RemoveFromRolesAsync(user, rolesActuales);
            }

            var resultado = await _userManager.AddToRoleAsync(user, nuevoRol);
            TempData[resultado.Succeeded ? "MensajeAdmin" : "ErrorAdmin"] = resultado.Succeeded
                ? $"Rol de {user.Email} cambiado a {nuevoRol} exitosamente."
                : "No se pudo cambiar el rol del usuario.";

            return RedirectToAction(nameof(Usuarios));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AlternarEstado(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                TempData["ErrorAdmin"] = "Usuario no válido.";
                return RedirectToAction(nameof(Usuarios));
            }

            var user = await _userManager.FindByIdAsync(id);
            if (user == null)
            {
                TempData["ErrorAdmin"] = "Usuario no encontrado.";
                return RedirectToAction(nameof(Usuarios));
            }

            var correoActual = User.Identity?.Name;
            if (user.EstaActivo &&
                !string.IsNullOrWhiteSpace(correoActual) &&
                string.Equals(user.Email, correoActual, StringComparison.OrdinalIgnoreCase))
            {
                TempData["ErrorAdmin"] = "No puedes deshabilitar tu propia cuenta mientras tienes sesión iniciada.";
                return RedirectToAction(nameof(Usuarios));
            }

            if (user.EstaActivo && await _userManager.IsInRoleAsync(user, "Administrador"))
            {
                var admins = await _userManager.GetUsersInRoleAsync("Administrador");
                var adminsActivos = admins.Where(a => a.EstaActivo).ToList();
                if (adminsActivos.Count <= 1 && adminsActivos.Any(a => a.Id == user.Id))
                {
                    TempData["ErrorAdmin"] = "No se puede deshabilitar al único Administrador activo del sistema.";
                    return RedirectToAction(nameof(Usuarios));
                }
            }

            user.EstaActivo = !user.EstaActivo;
            var resultado = await _userManager.UpdateAsync(user);

            TempData[resultado.Succeeded ? "MensajeAdmin" : "ErrorAdmin"] = resultado.Succeeded
                ? (user.EstaActivo ? "Cuenta habilitada exitosamente." : "Cuenta deshabilitada exitosamente.")
                : "No se pudo cambiar el estado de la cuenta.";

            return RedirectToAction(nameof(Usuarios));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EliminarUsuario(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null)
            {
                TempData["ErrorAdmin"] = "Usuario no encontrado.";
                return RedirectToAction(nameof(Usuarios));
            }

            var correoActual = User.Identity?.Name;
            if (!string.IsNullOrWhiteSpace(correoActual) &&
                string.Equals(user.Email, correoActual, StringComparison.OrdinalIgnoreCase))
            {
                TempData["ErrorAdmin"] = "No puedes eliminar tu propia cuenta mientras tienes sesión iniciada.";
                return RedirectToAction(nameof(Usuarios));
            }

            var resultado = await _userManager.DeleteAsync(user);
            TempData[resultado.Succeeded ? "MensajeAdmin" : "ErrorAdmin"] = resultado.Succeeded
                ? $"Usuario {user.Email} eliminado exitosamente."
                : "No se pudo eliminar el usuario.";

            return RedirectToAction(nameof(Usuarios));
        }

        private async Task<List<UsuarioAdminViewModel>> ObtenerUsuariosAsync()
        {
            var lista = new List<UsuarioAdminViewModel>();

            try
            {
                var usuarios = await _userManager.Users.ToListAsync();

                foreach (var u in usuarios)
                {
                    if (u == null) continue;

                    var roles = await _userManager.GetRolesAsync(u);
                    var fechaRegistro = u.FechaRegistro == default
                        ? DateTime.Now
                        : u.FechaRegistro;

                    lista.Add(new UsuarioAdminViewModel
                    {
                        Id = u.Id ?? "",
                        NombreCompleto = string.IsNullOrWhiteSpace(u.NombreCompleto)
                            ? (u.Email ?? "Usuario")
                            : u.NombreCompleto,
                        Email = u.Email ?? "",
                        Rol = roles.FirstOrDefault() ?? "Cliente",
                        EstaActivo = u.EstaActivo,
                        FechaRegistro = fechaRegistro
                    });
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorAdmin"] = $"Error al consultar usuarios: {ex.Message}";
            }

            ViewBag.MensajeAdmin = TempData["MensajeAdmin"]?.ToString();
            ViewBag.ErrorAdmin = TempData["ErrorAdmin"]?.ToString();

            return lista;
        }
    }
}