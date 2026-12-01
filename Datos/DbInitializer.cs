using AutenticacionSegura.Models;
using Microsoft.AspNetCore.Identity;

namespace AutenticacionSegura.Datos
{
    public static class DbInitializer
    {
        public static async Task SeedAsync(IServiceProvider serviceProvider)
        {
            var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();

            string[] roles = { "Administrador", "Cliente" };
            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    await roleManager.CreateAsync(new IdentityRole(role));
                }
            }

            await AsegurarUsuarioAsync(
                userManager,
                "admin@gmail.com",
                "admin.1234",
                "Administrador del Sistema",
                "Administrador");

            await AsegurarUsuarioAsync(
                userManager,
                "erikasamantaaguirrearellano@gmail.com",
                "er1k4Agurr",
                "Erika Aguirre",
                "Cliente");
        }

        private static async Task AsegurarUsuarioAsync(
            UserManager<ApplicationUser> userManager,
            string email,
            string password,
            string nombreCompleto,
            string rol)
        {
            var user = await userManager.FindByEmailAsync(email);
            if (user == null)
            {
                user = new ApplicationUser
                {
                    UserName = email,
                    Email = email,
                    NombreCompleto = nombreCompleto,
                    EstaActivo = true,
                    EmailConfirmed = true,
                    LockoutEnabled = true,
                    FechaRegistro = DateTime.Now
                };

                var result = await userManager.CreateAsync(user, password);
                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(user, rol);
                }
            }
            else
            {
                bool requiereUpdate = false;

                if (string.IsNullOrWhiteSpace(user.NombreCompleto))
                {
                    user.NombreCompleto = nombreCompleto;
                    requiereUpdate = true;
                }

                if (!user.EstaActivo)
                {
                    user.EstaActivo = true;
                    requiereUpdate = true;
                }

                if (!user.LockoutEnabled)
                {
                    user.LockoutEnabled = true;
                    requiereUpdate = true;
                }

                if (requiereUpdate)
                {
                    await userManager.UpdateAsync(user);
                }

                if (!await userManager.IsInRoleAsync(user, rol))
                {
                    await userManager.AddToRoleAsync(user, rol);
                }
            }
        }
    }
}