using AutenticacionSegura.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AutenticacionSegura.Controllers
{
    [Authorize(Roles = "Admin")]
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

        public class UsuarioAdminItem
        {
            public string Id { get; set; } = "";
            public string NombreCompleto { get; set; } = "";
            public string Email { get; set; } = "";
            public string RolActual { get; set; } = "Cliente";
            public bool EstaActivo { get; set; }
            public DateTime FechaRegistro { get; set; }
            public bool EsUsuarioActual { get; set; }
        }

        [HttpGet]
        public async Task<IActionResult> Usuarios()
        {
            var usuarios = await _userManager.Users
                .OrderByDescending(u => u.FechaRegistro)
                .ToListAsync();

            var usuarioActualId = _userManager.GetUserId(User);
            var lista = new List<UsuarioAdminItem>();

            foreach (var u in usuarios)
            {
                var roles = await _userManager.GetRolesAsync(u);
                var rolPrincipal = roles.Contains("Admin")
                    ? "Admin"
                    : (roles.FirstOrDefault() ?? "Cliente");

                lista.Add(new UsuarioAdminItem
                {
                    Id = u.Id,
                    NombreCompleto = string.IsNullOrWhiteSpace(u.NombreCompleto) ? (u.Email ?? u.UserName ?? "") : u.NombreCompleto,
                    Email = u.Email ?? u.UserName ?? "",
                    RolActual = rolPrincipal,
                    EstaActivo = u.EstaActivo,
                    FechaRegistro = u.FechaRegistro,
                    EsUsuarioActual = u.Id == usuarioActualId
                });
            }

            ViewBag.MensajeAdmin = TempData["MensajeAdmin"]?.ToString();
            ViewBag.ErrorAdmin = TempData["ErrorAdmin"]?.ToString();
            return View(lista);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CambiarRol(string id, string nuevoRol)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                TempData["ErrorAdmin"] = "Usuario no válido.";
                return RedirectToAction(nameof(Usuarios));
            }

            var rolDestino = string.Equals(nuevoRol, "Admin", StringComparison.OrdinalIgnoreCase)
                ? "Admin"
                : "Cliente";

            if (!await _roleManager.RoleExistsAsync(rolDestino))
            {
                await _roleManager.CreateAsync(new IdentityRole(rolDestino));
            }

            var user = await _userManager.FindByIdAsync(id);
            if (user == null)
            {
                TempData["ErrorAdmin"] = "No se encontró el usuario seleccionado.";
                return RedirectToAction(nameof(Usuarios));
            }

            var rolesActuales = await _userManager.GetRolesAsync(user);
            if (rolesActuales.Any())
            {
                var removeResult = await _userManager.RemoveFromRolesAsync(user, rolesActuales);
                if (!removeResult.Succeeded)
                {
                    TempData["ErrorAdmin"] = "No se pudieron quitar los roles anteriores del usuario.";
                    return RedirectToAction(nameof(Usuarios));
                }
            }

            var addResult = await _userManager.AddToRoleAsync(user, rolDestino);
            if (!addResult.Succeeded)
            {
                TempData["ErrorAdmin"] = "No se pudo asignar el nuevo rol al usuario.";
                return RedirectToAction(nameof(Usuarios));
            }

            TempData["MensajeAdmin"] = $"El rol de {user.Email} se cambió a {rolDestino}.";
            return RedirectToAction(nameof(Usuarios));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Eliminar(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                TempData["ErrorAdmin"] = "Usuario no válido.";
                return RedirectToAction(nameof(Usuarios));
            }

            var usuarioActualId = _userManager.GetUserId(User);
            if (id == usuarioActualId)
            {
                TempData["ErrorAdmin"] = "No puedes eliminar tu propia cuenta mientras estás conectado.";
                return RedirectToAction(nameof(Usuarios));
            }

            var user = await _userManager.FindByIdAsync(id);
            if (user == null)
            {
                TempData["ErrorAdmin"] = "El usuario ya no existe.";
                return RedirectToAction(nameof(Usuarios));
            }

            var correo = user.Email ?? user.UserName ?? id;
            var deleteResult = await _userManager.DeleteAsync(user);
            if (!deleteResult.Succeeded)
            {
                TempData["ErrorAdmin"] = $"No se pudo eliminar a {correo}.";
                return RedirectToAction(nameof(Usuarios));
            }

            TempData["MensajeAdmin"] = $"Usuario {correo} eliminado correctamente.";
            return RedirectToAction(nameof(Usuarios));
        }
    }
}