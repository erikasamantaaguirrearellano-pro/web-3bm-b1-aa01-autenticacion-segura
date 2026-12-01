using AutenticacionSegura.Models;
using AutenticacionSegura.Models.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AutenticacionSegura.Negocio
{
    public class UsuarioServicio : IUsuarioServicio
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly RoleManager<IdentityRole> _roleManager;

        public UsuarioServicio(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            RoleManager<IdentityRole> roleManager)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _roleManager = roleManager;
        }

        public async Task<IdentityResult> RegistrarClienteAsync(RegistroViewModel modelo)
        {
            var user = new ApplicationUser
            {
                UserName = modelo.Email,
                Email = modelo.Email,
                NombreCompleto = modelo.NombreCompleto,
                EstaActivo = true,
                EmailConfirmed = true
            };

            var result = await _userManager.CreateAsync(user, modelo.Password);
            if (result.Succeeded)
            {
                // Regla obligatoria: Todo nuevo usuario recibe el rol Cliente
                await _userManager.AddToRoleAsync(user, "Cliente");
            }

            return result;
        }

        public async Task<SignInResult> IniciarSesionAsync(LoginViewModel modelo)
        {
            var user = await _userManager.FindByEmailAsync(modelo.Email);
            if (user == null)
            {
                return SignInResult.Failed;
            }

            if (!user.EstaActivo)
            {
                return SignInResult.NotAllowed;
            }

            return await _signInManager.PasswordSignInAsync(
                modelo.Email,
                modelo.Password,
                isPersistent: modelo.RememberMe,
                lockoutOnFailure: true);
        }

        public async Task CerrarSesionAsync()
        {
            await _signInManager.SignOutAsync();
        }

        public async Task<string?> GenerarTokenRecuperacionAsync(string email)
        {
            var user = await _userManager.FindByEmailAsync(email);
            if (user == null || !user.EstaActivo) return null;

            return await _userManager.GeneratePasswordResetTokenAsync(user);
        }

        public async Task<IdentityResult> RestablecerPasswordAsync(ResetPasswordViewModel modelo)
        {
            var user = await _userManager.FindByEmailAsync(modelo.Email);
            if (user == null)
            {
                return IdentityResult.Failed(new IdentityError { Description = "El usuario no existe." });
            }

            return await _userManager.ResetPasswordAsync(user, modelo.Token, modelo.Password);
        }

        public async Task<PerfilViewModel?> ObtenerPerfilAsync(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null) return null;

            var roles = await _userManager.GetRolesAsync(user);

            return new PerfilViewModel
            {
                Id = user.Id,
                NombreCompleto = user.NombreCompleto,
                Email = user.Email ?? string.Empty,
                Rol = roles.FirstOrDefault() ?? "Sin Rol"
            };
        }

        public async Task<IdentityResult> CambiarPasswordAsync(string userId, CambiarPasswordViewModel modelo)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                return IdentityResult.Failed(new IdentityError { Description = "Usuario no encontrado." });
            }

            return await _userManager.ChangePasswordAsync(user, modelo.PasswordActual, modelo.PasswordNueva);
        }

        public async Task<List<UsuarioAdminViewModel>> ListarTodosUsuariosAsync()
        {
            var usuarios = await _userManager.Users.ToListAsync();
            var lista = new List<UsuarioAdminViewModel>();

            foreach (var u in usuarios)
            {
                var roles = await _userManager.GetRolesAsync(u);
                lista.Add(new UsuarioAdminViewModel
                {
                    Id = u.Id,
                    NombreCompleto = u.NombreCompleto,
                    Email = u.Email ?? "",
                    Rol = roles.FirstOrDefault() ?? "Sin Rol",
                    EstaActivo = u.EstaActivo,
                    FechaRegistro = u.FechaRegistro
                });
            }

            return lista;
        }

        public async Task<(bool Exito, string Mensaje)> CambiarRolAsync(string userId, string nuevoRol, string usuarioLogueadoId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null) return (false, "Usuario no encontrado.");

            if (!await _roleManager.RoleExistsAsync(nuevoRol)) return (false, "El rol especificado no existe.");

            var rolesActuales = await _userManager.GetRolesAsync(user);

            // Regla de seguridad: Impedir quitar el rol al último administrador activo
            if (rolesActuales.Contains("Administrador") && nuevoRol != "Administrador")
            {
                var admins = await _userManager.GetUsersInRoleAsync("Administrador");
                var adminsActivos = admins.Where(a => a.EstaActivo).ToList();
                if (adminsActivos.Count <= 1 && adminsActivos.Any(a => a.Id == user.Id))
                {
                    return (false, "No se puede remover el rol al único Administrador activo del sistema.");
                }
            }

            await _userManager.RemoveFromRolesAsync(user, rolesActuales);
            await _userManager.AddToRoleAsync(user, nuevoRol);

            return (true, "Rol actualizado correctamente.");
        }

        public async Task<(bool Exito, string Mensaje)> AlternarEstadoCuentaAsync(string userId, string usuarioLogueadoId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null) return (false, "Usuario no encontrado.");

            if (user.Id == usuarioLogueadoId)
            {
                return (false, "No puede deshabilitar su propia cuenta en sesión.");
            }

            if (user.EstaActivo && await _userManager.IsInRoleAsync(user, "Administrador"))
            {
                var admins = await _userManager.GetUsersInRoleAsync("Administrador");
                var adminsActivos = admins.Where(a => a.EstaActivo).ToList();
                if (adminsActivos.Count <= 1 && adminsActivos.Any(a => a.Id == user.Id))
                {
                    return (false, "No se puede deshabilitar al último Administrador activo.");
                }
            }

            user.EstaActivo = !user.EstaActivo;
            var result = await _userManager.UpdateAsync(user);

            return result.Succeeded
                ? (true, user.EstaActivo ? "Cuenta habilitada exitosamente." : "Cuenta deshabilitada exitosamente.")
                : (false, "Error al actualizar el estado de la cuenta.");
        }
    }
}
