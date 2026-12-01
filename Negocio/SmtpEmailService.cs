using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace AutenticacionSegura.Negocio
{
    public class SmtpEmailService : IEmailService
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<SmtpEmailService> _logger;

        public SmtpEmailService(IConfiguration configuration, ILogger<SmtpEmailService> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        public async Task EnviarCorreoAsync(string para, string asunto, string cuerpoHtml)
        {
            var host = _configuration["Smtp:Host"] ?? "smtp.gmail.com";
            var port = int.TryParse(_configuration["Smtp:Port"], out var p) ? p : 587;
            var user = _configuration["Smtp:User"] ?? throw new InvalidOperationException("Falta Smtp:User en appsettings.json.");
            var pass = _configuration["Smtp:Pass"] ?? throw new InvalidOperationException("Falta Smtp:Pass en appsettings.json.");
            var from = _configuration["Smtp:From"] ?? user;

            using var message = new MailMessage
            {
                From = new MailAddress(from, "Taller Automotriz - Seguridad"),
                Subject = asunto,
                Body = cuerpoHtml,
                IsBodyHtml = true
            };
            message.To.Add(para);

            using var client = new SmtpClient(host, port)
            {
                Credentials = new NetworkCredential(user, pass),
                EnableSsl = true,
                DeliveryMethod = SmtpDeliveryMethod.Network,
                UseDefaultCredentials = false
            };

            try
            {
                await client.SendMailAsync(message);
                _logger.LogInformation("Correo enviado a {Email}", para);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error SMTP al enviar correo a {Email}: {Message}", para, ex.Message);
                throw;
            }
        }
    }
}