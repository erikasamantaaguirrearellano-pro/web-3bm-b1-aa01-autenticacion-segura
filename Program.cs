using AutenticacionSegura.Datos;
using AutenticacionSegura.Models;
using AutenticacionSegura.Negocio;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("No se encontró la cadena de conexión 'DefaultConnection'.");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString, sqlOptions =>
    {
        sqlOptions.EnableRetryOnFailure(
            maxRetryCount: 2,
            maxRetryDelay: TimeSpan.FromSeconds(2),
            errorNumbersToAdd: null);
        sqlOptions.CommandTimeout(5);
    }));

builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    options.Password.RequireDigit = false;
    options.Password.RequireLowercase = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequiredLength = 6;

    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(1);
    options.Lockout.MaxFailedAccessAttempts = 3;
    options.Lockout.AllowedForNewUsers = true;

    options.User.RequireUniqueEmail = true;
    options.SignIn.RequireConfirmedAccount = false;
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccesoDenegado";
});

builder.Services.AddMemoryCache();
builder.Services.AddScoped<IEmailService, SmtpEmailService>();
builder.Services.AddScoped<IUsuarioServicio, UsuarioServicio>();
builder.Services.AddControllersWithViews();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var logger = services.GetRequiredService<ILogger<Program>>();
    try
    {
        var context = services.GetRequiredService<ApplicationDbContext>();
        await context.Database.EnsureCreatedAsync();

        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

        foreach (var rol in new[] { "Admin", "Cliente" })
        {
            if (!await roleManager.RoleExistsAsync(rol))
            {
                await roleManager.CreateAsync(new IdentityRole(rol));
            }
        }

        // Usuario Administrador
        var adminEmail = "admin@gmail.com";
        var adminUser = await userManager.FindByEmailAsync(adminEmail);
        if (adminUser == null)
        {
            adminUser = new ApplicationUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                NombreCompleto = "Administrador del Sistema",
                EstaActivo = true,
                EmailConfirmed = true,
                LockoutEnabled = true,
                FechaRegistro = DateTime.Now
            };
            var createdAdmin = await userManager.CreateAsync(adminUser, "admin.1234");
            if (createdAdmin.Succeeded)
            {
                await userManager.AddToRoleAsync(adminUser, "Admin");
            }
        }
        else if (!await userManager.IsInRoleAsync(adminUser, "Admin"))
        {
            await userManager.AddToRoleAsync(adminUser, "Admin");
        }

        // Usuario Cliente (Erika Aguirre)
        var clienteEmail = "erikasamantaaguirrearellano@gmail.com";
        var clienteUser = await userManager.FindByEmailAsync(clienteEmail);
        if (clienteUser == null)
        {
            clienteUser = new ApplicationUser
            {
                UserName = clienteEmail,
                Email = clienteEmail,
                NombreCompleto = "Erika Aguirre",
                EstaActivo = true,
                EmailConfirmed = true,
                LockoutEnabled = true,
                FechaRegistro = DateTime.Now
            };
            var createdCliente = await userManager.CreateAsync(clienteUser, "er1k4Agurr");
            if (createdCliente.Succeeded)
            {
                await userManager.AddToRoleAsync(clienteUser, "Cliente");
            }
        }
        else if (!await userManager.IsInRoleAsync(clienteUser, "Cliente"))
        {
            await userManager.AddToRoleAsync(clienteUser, "Cliente");
        }
    }
    catch (Exception ex)
    {
        logger.LogWarning(ex, "No se pudo inicializar roles o usuarios al iniciar la aplicación.");
    }
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}

app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();