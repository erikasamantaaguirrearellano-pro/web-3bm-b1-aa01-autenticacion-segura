namespace AutenticacionSegura.Negocio
{
    public interface IEmailService
    {
        Task EnviarCorreoAsync(string para, string asunto, string cuerpoHtml);
    }
}
