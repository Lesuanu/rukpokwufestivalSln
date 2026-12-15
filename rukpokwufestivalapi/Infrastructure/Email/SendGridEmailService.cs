using rukpokwufestivalapi.Features.Services;
using SendGrid;
using SendGrid.Helpers.Mail;
using System.Net.Mail;

public class SendGridEmailService : IEmailService
{
    private readonly string _apiKey;
    private readonly string _fromEmail;

    public SendGridEmailService(IConfiguration config)
    {
        _apiKey = config["SendGrid:ApiKey"]!;
        _fromEmail = config["SendGrid:FromEmail"]!;
    }

    public Task SendEmailAsync(string to, string subject, string htmlBody)
    {
        throw new NotImplementedException();
    }

    public async Task SendPasswordResetEmailAsync(string toEmail, string resetLink)
    {
        var client = new SendGridClient(_apiKey);
        var from = new EmailAddress(_fromEmail, "RUFEST");
        var subject = "Reset Your RUFEST Password";
        var to = new EmailAddress(toEmail);

        var htmlContent = $@"
            <h2>Reset Your Password</h2>
            <p>Click the button below to reset your password. This link expires in 1 hour.</p>
            <a href='{resetLink}' style='background:#f97316;color:#fff;padding:12px 24px;text-decoration:none;border-radius:8px;display:inline-block;'>
                Reset Password
            </a>
            <p>If you didn't request this, ignore this email.</p>
        ";

        var msg = MailHelper.CreateSingleEmail(from, to, subject, "", htmlContent);
        await client.SendEmailAsync(msg);
    }
}