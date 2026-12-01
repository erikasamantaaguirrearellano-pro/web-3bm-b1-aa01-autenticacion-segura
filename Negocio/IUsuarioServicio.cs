using AutenticacionSegura.Models.ViewModels;
using Microsoft.AspNetCore.Identity;

namespace AutenticacionSegura.Negocio
{
    public interface IUsuarioServicio
    {
        Task<IdentityResult> RegistrarClienteAsync(RegistroViewModel modelo);
        Task<SignInResult> IniciarSesionAsync(LoginViewModel modelo);
        Task CerrarSesionAsync();
        Task<string?> GenerarTokenRecuperacionAsync(string email);
        Task<IdentityResult> RestablecerPasswordAsync(ResetPasswordViewModel modelo);
        Task<PerfilViewModel?> ObtenerPerfilAsync(string userId);
        Task<IdentityResult> CambiarPasswordAsync(string userId, CambiarPasswordViewModel modelo);
        Task<List<UsuarioAdminViewModel>> ListarTodosUsuariosAsync();
        Task<(bool Exito, string Mensaje)> CambiarRolAsync(string userId, string nuevoRol, string usuarioLogueadoId);
        Task<(bool Exito, string Mensaje)> AlternarEstadoCuentaAsync(string userId, string usuarioLogueadoId);
    }
}
