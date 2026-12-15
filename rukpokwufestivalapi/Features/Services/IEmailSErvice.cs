namespace rukpokwufestivalapi.Features.Services
{
    public interface IEmailService
    {
        Task SendEmailAsync(string to, string subject, string htmlBody);
        Task SendPasswordResetEmailAsync(string toEmail, string resetLink);
    }
}
