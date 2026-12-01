using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Configuration;

namespace AutenticacionSegura.Negocio
{
    public class SmtpEmailService : IEmailService
    {
        private readonly IConfiguration _configuration;

        public SmtpEmailService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public async Task EnviarCorreoAsync(string para, string asunto, string cuerpoHtml)
        {
            var smtp = _configuration.GetSection("Smtp");
            var host = smtp["Host"] ?? "smtp.gmail.com";
            var port = int.TryParse(smtp["Port"], out var p) ? p : 587;
            var user = smtp["User"] ?? throw new InvalidOperationException("Falta Smtp:User");
            var pass = (smtp["Pass"] ?? throw new InvalidOperationException("Falta Smtp:Pass")).Replace(" ", "");
            var from = smtp["From"] ?? user;
            var enableSsl = !bool.TryParse(smtp["EnableSsl"], out var ssl) || ssl;

            using var client = new SmtpClient(host, port)
            {
                EnableSsl = enableSsl,
                UseDefaultCredentials = false,
                Credentials = new NetworkCredential(user, pass),
                DeliveryMethod = SmtpDeliveryMethod.Network,
                Timeout = 10000
            };

            using var message = new MailMessage
            {
                From = new MailAddress(from, "Taller Automotriz"),
                Subject = asunto,
                Body = cuerpoHtml,
                IsBodyHtml = true
            };

            message.To.Add(para);
            await client.SendMailAsync(message);
        }
    }
}