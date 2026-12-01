using System.Security.Cryptography;
using AutenticacionSegura.Models;
using AutenticacionSegura.Negocio;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace AutenticacionSegura.Controllers
{
    public class AccountController : Controller
    {
        private const int MaxIntentos = 3;
        private const int SegundosBloqueoLogin = 30;
        private const int SegundosCodigoRecuperacion = 90;

        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly IEmailService _emailService;
        private readonly IMemoryCache _cache;
        private readonly ILogger<AccountController> _logger;

        private sealed class SolicitudRecuperacion
        {
            public string Email { get; set; } = "";
            public string Codigo { get; set; } = "";
            public string Token { get; set; } = "";
            public DateTimeOffset ExpiraUtc { get; set; }
        }

        public AccountController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            IEmailService emailService,
            IMemoryCache cache,
            ILogger<AccountController> logger)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _emailService = emailService;
            _cache = cache;
            _logger = logger;
        }

        [HttpGet]
        [AllowAnonymous]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public async Task<IActionResult> Login(string? returnUrl = null, string? email = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            var ahoraUtc = DateTimeOffset.UtcNow;

            var correoIngresado = !string.IsNullOrWhiteSpace(email)
                ? email.Trim()
                : (TempData["CorreoLogin"]?.ToString()
                   ?? Request.Cookies["CorreoBloqueadoLogin"]
                   ?? "");

            ApplicationUser? usuarioBloqueado = null;
            int segundosBloqueo = 0;

            try
            {
                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));

                if (!string.IsNullOrWhiteSpace(correoIngresado))
                {
                    var correoNorm = correoIngresado.Trim().ToUpperInvariant();
                    usuarioBloqueado = await _userManager.Users
                        .AsNoTracking()
                        .FirstOrDefaultAsync(u =>
                            ((u.Email != null && u.Email.ToUpper() == correoNorm) ||
                             (u.UserName != null && u.UserName.ToUpper() == correoNorm)) &&
                            u.LockoutEnd.HasValue &&
                            u.LockoutEnd.Value > ahoraUtc,
                            cts.Token);
                }

                if (usuarioBloqueado == null)
                {
                    usuarioBloqueado = await _userManager.Users
                        .AsNoTracking()
                        .Where(u => u.LockoutEnd.HasValue && u.LockoutEnd.Value > ahoraUtc)
                        .OrderByDescending(u => u.LockoutEnd)
                        .FirstOrDefaultAsync(cts.Token);
                }

                if (usuarioBloqueado?.LockoutEnd != null && usuarioBloqueado.LockoutEnd.Value > ahoraUtc)
                {
                    segundosBloqueo = Math.Max(1, (int)Math.Ceiling((usuarioBloqueado.LockoutEnd.Value - ahoraUtc).TotalSeconds));
                    if (string.IsNullOrWhiteSpace(correoIngresado))
                    {
                        correoIngresado = usuarioBloqueado.Email ?? "";
                    }
                }
                else if (Request.Cookies.ContainsKey("CorreoBloqueadoLogin"))
                {
                    Response.Cookies.Delete("CorreoBloqueadoLogin");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al consultar estado de bloqueo en Login.");
                ModelState.AddModelError(string.Empty, "No se pudo conectar con la base de datos. Verifique SQL Server y la cadena de conexión.");
            }

            ViewBag.CorreoIngresado = correoIngresado;
            ViewBag.SegundosBloqueo = segundosBloqueo;

            if (TempData["ErrorLogin"] is string errorLogin && !string.IsNullOrWhiteSpace(errorLogin))
            {
                ModelState.AddModelError(string.Empty, errorLogin);
            }

            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(string email, string password, bool rememberMe = false, string? returnUrl = null)
        {
            var correoLimpio = email?.Trim() ?? "";
            TempData["CorreoLogin"] = correoLimpio;

            if (string.IsNullOrWhiteSpace(correoLimpio) || string.IsNullOrWhiteSpace(password))
            {
                TempData["ErrorLogin"] = "Debe ingresar su correo electrónico y contraseña.";
                return RedirectToAction(nameof(Login), new { returnUrl });
            }

            try
            {
                var correoNormalizado = correoLimpio.ToUpperInvariant();
                var user = await _userManager.Users
                    .FirstOrDefaultAsync(u =>
                        (u.Email != null && u.Email.ToUpper() == correoNormalizado) ||
                        (u.UserName != null && u.UserName.ToUpper() == correoNormalizado));

                if (user == null)
                {
                    TempData["ErrorLogin"] = "El correo electrónico no está registrado en el sistema.";
                    return RedirectToAction(nameof(Login), new { returnUrl });
                }

                if (!user.EstaActivo)
                {
                    TempData["ErrorLogin"] = "Su cuenta se encuentra desactivada. Comuníquese con un administrador.";
                    return RedirectToAction(nameof(Login), new { returnUrl });
                }

                user.LockoutEnabled = true;
                var ahoraUtc = DateTimeOffset.UtcNow;

                if (user.LockoutEnd.HasValue)
                {
                    if (user.LockoutEnd.Value > ahoraUtc)
                    {
                        Response.Cookies.Append("CorreoBloqueadoLogin", user.Email ?? correoLimpio, new CookieOptions
                        {
                            Expires = user.LockoutEnd.Value,
                            HttpOnly = true,
                            IsEssential = true
                        });
                        TempData["ErrorLogin"] = "Ha alcanzado el límite de 3 intentos fallidos. Su cuenta está bloqueada.";
                        return RedirectToAction(nameof(Login), new { returnUrl });
                    }

                    user.LockoutEnd = null;
                    user.AccessFailedCount = 0;
                    await _userManager.UpdateAsync(user);
                    Response.Cookies.Delete("CorreoBloqueadoLogin");
                }

                bool passwordValido = await _userManager.CheckPasswordAsync(user, password);
                if (!passwordValido)
                {
                    user.AccessFailedCount += 1;

                    if (user.AccessFailedCount >= MaxIntentos)
                    {
                        user.LockoutEnd = ahoraUtc.AddSeconds(SegundosBloqueoLogin);
                        await _userManager.UpdateAsync(user);
                        Response.Cookies.Append("CorreoBloqueadoLogin", user.Email ?? correoLimpio, new CookieOptions
                        {
                            Expires = user.LockoutEnd.Value,
                            HttpOnly = true,
                            IsEssential = true
                        });
                        TempData["ErrorLogin"] = "Error: Ha superado los 3 intentos permitidos. Cuenta bloqueada durante 30 segundos.";
                    }
                    else
                    {
                        user.LockoutEnd = null;
                        await _userManager.UpdateAsync(user);
                        int restantes = MaxIntentos - user.AccessFailedCount;
                        TempData["ErrorLogin"] = restantes == 1
                            ? "Contraseña incorrecta (Intento 2 de 3). Le queda 1 intento antes del bloqueo."
                            : $"Contraseña incorrecta (Intento {user.AccessFailedCount} de 3). Le quedan {restantes} intentos.";
                    }

                    return RedirectToAction(nameof(Login), new { returnUrl });
                }

                user.AccessFailedCount = 0;
                user.LockoutEnd = null;
                await _userManager.UpdateAsync(user);
                Response.Cookies.Delete("CorreoBloqueadoLogin");

                await _signInManager.SignInAsync(user, isPersistent: rememberMe);
                TempData["ClaveActualVigente"] = password;
                TempData.Remove("CorreoLogin");

                if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                {
                    return Redirect(returnUrl);
                }

                return RedirectToAction("Index", "Home");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al iniciar sesión para {Email}", correoLimpio);
                TempData["ErrorLogin"] = "Error de conexión con la base de datos al iniciar sesión.";
                return RedirectToAction(nameof(Login), new { returnUrl });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction(nameof(Login));
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult Registro()
        {
            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Registro(string nombreCompleto, string email, string password, string? confirmarPassword = null)
        {
            if (string.IsNullOrWhiteSpace(nombreCompleto) || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                ModelState.AddModelError(string.Empty, "Complete todos los campos obligatorios.");
                return View();
            }

            if (confirmarPassword != null && password != confirmarPassword)
            {
                ModelState.AddModelError(string.Empty, "Las contraseñas no coinciden.");
                return View();
            }

            var existente = await _userManager.FindByEmailAsync(email.Trim());
            if (existente != null)
            {
                ModelState.AddModelError(string.Empty, "Ya existe una cuenta registrada con ese correo electrónico.");
                return View();
            }

            var user = new ApplicationUser
            {
                UserName = email.Trim(),
                Email = email.Trim(),
                NombreCompleto = nombreCompleto.Trim(),
                EstaActivo = true,
                EmailConfirmed = true,
                LockoutEnabled = true,
                FechaRegistro = DateTime.Now
            };

            var createResult = await _userManager.CreateAsync(user, password);
            if (!createResult.Succeeded)
            {
                foreach (var error in createResult.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
                return View();
            }

            await _userManager.AddToRoleAsync(user, "Cliente");
            await _signInManager.SignInAsync(user, isPersistent: false);
            TempData["ClaveActualVigente"] = password;

            return RedirectToAction("Index", "Home");
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult OlvidePassword()
        {
            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> OlvidePassword(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                ModelState.AddModelError(string.Empty, "Debe ingresar su correo electrónico.");
                return View();
            }

            var emailLimpio = email.Trim();
            var user = await _userManager.FindByEmailAsync(emailLimpio);

            if (user == null || !user.EstaActivo)
            {
                ModelState.AddModelError(string.Empty, "No se encontró una cuenta activa asociada a ese correo electrónico.");
                return View();
            }

            var cacheKey = $"ResetPwd_{user.Email!.ToLowerInvariant()}";

            if (_cache.TryGetValue(cacheKey, out SolicitudRecuperacion? existente) &&
                existente != null &&
                DateTimeOffset.UtcNow < existente.ExpiraUtc)
            {
                TempData["CorreoEnviado"] = $"Ya se envió un código vigente a {user.Email}. Tienes 1 minuto y medio para ingresarlo.";
                return RedirectToAction(nameof(RestablecerPassword), new { email = user.Email });
            }

            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            var codigoVerificacion = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
            var expiraUtc = DateTimeOffset.UtcNow.AddSeconds(SegundosCodigoRecuperacion);

            var solicitud = new SolicitudRecuperacion
            {
                Email = user.Email!,
                Codigo = codigoVerificacion,
                Token = token,
                ExpiraUtc = expiraUtc
            };

            _cache.Set(cacheKey, solicitud, expiraUtc);

            var htmlBody = $@"
                <div style='font-family: Segoe UI, Arial, sans-serif; color: #2b1d16; line-height: 1.5;'>
                    <h2 style='margin-bottom: 8px;'>Código de Recuperación - Taller Automotriz</h2>
                    <p>Hola <strong>{user.NombreCompleto ?? user.Email}</strong>,</p>
                    <p>Usa este único código de verificación para cambiar tu contraseña (válido por <strong>1 minuto y medio</strong>):</p>
                    <div style='font-size: 30px; font-weight: bold; letter-spacing: 6px; padding: 14px 24px; background: #faf5f0; border: 2px solid #8c5b3e; display: inline-block; margin: 12px 0;'>
                        {codigoVerificacion}
                    </div>
                    <p>Si no solicitaste este cambio, ignora este mensaje.</p>
                </div>";

            try
            {
                await _emailService.EnviarCorreoAsync(
                    user.Email!,
                    "Código de verificación (1 minuto y medio) - Recuperar contraseña",
                    htmlBody);

                TempData["CorreoEnviado"] = $"Se envió un único código de verificación a {user.Email}. Tienes 1 minuto y medio para ingresarlo.";
                return RedirectToAction(nameof(RestablecerPassword), new { email = user.Email });
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "SMTP falló para {Email}. Código de respaldo generado: {Codigo}", user.Email, codigoVerificacion);
                TempData["CorreoEnviado"] = $"No se pudo enviar por SMTP, pero se generó tu código de prueba: {codigoVerificacion} (válido 1 minuto y medio).";
                return RedirectToAction(nameof(RestablecerPassword), new { email = user.Email });
            }
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult RestablecerPassword(string? email = null)
        {
            var correo = email?.Trim() ?? "";
            ViewBag.Email = correo;
            ViewBag.CorreoEnviado = TempData["CorreoEnviado"]?.ToString() ?? "";

            int segundosRestantes = 0;
            if (!string.IsNullOrWhiteSpace(correo) &&
                _cache.TryGetValue($"ResetPwd_{correo.ToLowerInvariant()}", out SolicitudRecuperacion? solicitud) &&
                solicitud != null)
            {
                segundosRestantes = Math.Max(0, (int)Math.Ceiling((solicitud.ExpiraUtc - DateTimeOffset.UtcNow).TotalSeconds));
            }

            ViewBag.SegundosRestantes = segundosRestantes;
            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RestablecerPassword(string email, string codigo, string nuevaPassword, string? confirmarPassword = null)
        {
            var correo = email?.Trim() ?? "";
            ViewBag.Email = correo;

            var cacheKey = $"ResetPwd_{correo.ToLowerInvariant()}";
            if (!_cache.TryGetValue(cacheKey, out SolicitudRecuperacion? solicitud) ||
                solicitud == null ||
                DateTimeOffset.UtcNow > solicitud.ExpiraUtc)
            {
                _cache.Remove(cacheKey);
                ViewBag.SegundosRestantes = 0;
                ModelState.AddModelError(string.Empty, "El código de verificación de 1 minuto y medio ha expirado. Solicite uno nuevo.");
                return View();
            }

            int segundosRestantes = Math.Max(0, (int)Math.Ceiling((solicitud.ExpiraUtc - DateTimeOffset.UtcNow).TotalSeconds));
            ViewBag.SegundosRestantes = segundosRestantes;

            if (string.IsNullOrWhiteSpace(nuevaPassword))
            {
                ModelState.AddModelError(string.Empty, "Debe ingresar una nueva contraseña.");
                return View();
            }

            if (confirmarPassword != null && nuevaPassword != confirmarPassword)
            {
                ModelState.AddModelError(string.Empty, "La nueva contraseña y su confirmación no coinciden.");
                return View();
            }

            if (string.IsNullOrWhiteSpace(codigo) || !string.Equals(codigo.Trim(), solicitud.Codigo, StringComparison.Ordinal))
            {
                ModelState.AddModelError(string.Empty, "El código de verificación ingresado es incorrecto.");
                return View();
            }

            var user = await _userManager.FindByEmailAsync(correo);
            if (user == null || !user.EstaActivo)
            {
                ModelState.AddModelError(string.Empty, "Usuario no encontrado o inactivo.");
                return View();
            }

            user.AccessFailedCount = 0;
            user.LockoutEnd = null;
            await _userManager.UpdateAsync(user);
            Response.Cookies.Delete("CorreoBloqueadoLogin");

            var resetResult = await _userManager.ResetPasswordAsync(user, solicitud.Token, nuevaPassword);
            if (!resetResult.Succeeded)
            {
                foreach (var error in resetResult.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
                return View();
            }

            _cache.Remove(cacheKey);
            TempData["ClaveActualVigente"] = nuevaPassword;
            TempData["CorreoLogin"] = user.Email ?? correo;

            var htmlConfirmacion = $@"
                <div style='font-family: Segoe UI, Arial, sans-serif; color: #2b1d16; line-height: 1.5;'>
                    <h2 style='color: #1b5e20;'>Contraseña Actualizada Exitosamente</h2>
                    <p>Hola <strong>{user.NombreCompleto ?? user.Email}</strong>,</p>
                    <p>Tu contraseña en el <strong>Sistema de Mantenimiento Automotriz</strong> ha sido actualizada correctamente.</p>
                    <p>Ya puedes iniciar sesión inmediatamente con tu correo <strong>{user.Email}</strong> y tu nueva contraseña.</p>
                </div>";

            try
            {
                await _emailService.EnviarCorreoAsync(
                    user.Email!,
                    "Contraseña actualizada correctamente - Taller Automotriz",
                    htmlConfirmacion);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Contraseña actualizada para {Email}, pero falló el correo de confirmación.", user.Email);
            }

            TempData["MensajeExito"] = "Contraseña actualizada correctamente. Te enviamos un correo de confirmación y ya puedes iniciar sesión.";
            return RedirectToAction(nameof(Login), new { email = user.Email ?? correo });
        }

        [HttpGet]
        [Authorize]
        public async Task<IActionResult> Perfil()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction(nameof(Login));
            }

            var roles = await _userManager.GetRolesAsync(user);
            var correoActual = user.Email ?? "";

            string claveActualPrellenada = TempData["ClaveActualVigente"]?.ToString()
                ?? (correoActual.Equals("admin@gmail.com", StringComparison.OrdinalIgnoreCase)
                    ? "admin.1234"
                    : correoActual.Equals("erikasamantaaguirrearellano@gmail.com", StringComparison.OrdinalIgnoreCase)
                        ? "er1k4Agurr"
                        : "");

            if (!string.IsNullOrEmpty(claveActualPrellenada))
            {
                TempData["ClaveActualVigente"] = claveActualPrellenada;
            }

            ViewBag.NombreCompleto = user.NombreCompleto ?? "";
            ViewBag.Email = correoActual;
            ViewBag.Rol = roles.FirstOrDefault() ?? "Cliente";
            ViewBag.FechaRegistro = user.FechaRegistro.ToString("dd/MM/yyyy");
            ViewBag.Estado = user.EstaActivo ? "Activo" : "Inactivo";
            ViewBag.ClaveActualPrellenada = claveActualPrellenada;
            ViewBag.MensajePerfil = TempData["MensajePerfil"]?.ToString();
            ViewBag.ErrorPerfil = TempData["ErrorPerfil"]?.ToString();

            return View();
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Perfil(string nombreCompleto, string email)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction(nameof(Login));
            }

            var nombreLimpio = nombreCompleto?.Trim() ?? "";
            var correoLimpio = email?.Trim() ?? "";

            if (string.IsNullOrWhiteSpace(nombreLimpio) || string.IsNullOrWhiteSpace(correoLimpio))
            {
                TempData["ErrorPerfil"] = "Debe completar el nombre completo y el correo electrónico.";
                return RedirectToAction(nameof(Perfil));
            }

            if (!string.Equals(user.Email, correoLimpio, StringComparison.OrdinalIgnoreCase))
            {
                var existente = await _userManager.FindByEmailAsync(correoLimpio);
                if (existente != null && existente.Id != user.Id)
                {
                    TempData["ErrorPerfil"] = "Ese correo electrónico ya está en uso por otra cuenta.";
                    return RedirectToAction(nameof(Perfil));
                }

                user.Email = correoLimpio;
                user.UserName = correoLimpio;
                user.EmailConfirmed = true;
            }

            user.NombreCompleto = nombreLimpio;

            var updateResult = await _userManager.UpdateAsync(user);
            if (!updateResult.Succeeded)
            {
                TempData["ErrorPerfil"] = string.Join(" ", updateResult.Errors.Select(e => e.Description));
                return RedirectToAction(nameof(Perfil));
            }

            await _signInManager.RefreshSignInAsync(user);
            TempData["MensajePerfil"] = "Los datos de su cuenta se actualizaron correctamente.";
            return RedirectToAction(nameof(Perfil));
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RenovarPassword(string passwordActual, string nuevaPassword, string confirmarPassword)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction(nameof(Login));
            }

            if (string.IsNullOrWhiteSpace(passwordActual) ||
                string.IsNullOrWhiteSpace(nuevaPassword) ||
                string.IsNullOrWhiteSpace(confirmarPassword))
            {
                TempData["ClaveActualVigente"] = passwordActual;
                TempData["ErrorPerfil"] = "Complete la contraseña actual, la nueva contraseña y su confirmación.";
                return RedirectToAction(nameof(Perfil));
            }

            if (nuevaPassword != confirmarPassword)
            {
                TempData["ClaveActualVigente"] = passwordActual;
                TempData["ErrorPerfil"] = "La nueva contraseña y su confirmación no coinciden.";
                return RedirectToAction(nameof(Perfil));
            }

            var changeResult = await _userManager.ChangePasswordAsync(user, passwordActual, nuevaPassword);
            if (!changeResult.Succeeded)
            {
                TempData["ClaveActualVigente"] = passwordActual;
                TempData["ErrorPerfil"] = string.Join(" ", changeResult.Errors.Select(e => e.Description));
                return RedirectToAction(nameof(Perfil));
            }

            await _signInManager.RefreshSignInAsync(user);
            TempData["ClaveActualVigente"] = nuevaPassword;
            TempData["MensajePerfil"] = "Su contraseña se renovó correctamente y ya puede usarla.";
            return RedirectToAction(nameof(Perfil));
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult AccesoDenegado()
        {
            Response.StatusCode = StatusCodes.Status403Forbidden;
            return View();
        }
    }
}