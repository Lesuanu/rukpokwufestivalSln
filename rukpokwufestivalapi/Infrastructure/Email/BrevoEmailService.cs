using rukpokwufestivalapi.Features.Services;
using SendGrid;
using SendGrid.Helpers.Mail;
using System.Text;
using System.Text.Json;

namespace rukpokwufestivalapi.Infrastructure.Email;

public class BrevoEmailService : IEmailService
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _config;

    public BrevoEmailService(HttpClient httpClient, IConfiguration config)
    {
        _httpClient = httpClient;
        _config = config;
    }
    public async Task SendEmailAsync(string to, string subject, string htmlBody)
    {
        var apiKey = _config["Brevo:ApiKey"];
        if (string.IsNullOrWhiteSpace(apiKey))
            throw new InvalidOperationException("Brevo:ApiKey is not configured.");

        var fromEmail = _config["Brevo:FromEmail"] ?? "noreply@rufest.org";
        var fromName = _config["Brevo:FromName"] ?? "Rukpokwu Festival (RUFEST)";

        var payload = new
        {
            sender = new { name = fromName, email = fromEmail },
            to = new[] { new { email = to } },
            subject,
            htmlContent = htmlBody
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.brevo.com/v3/smtp/email");
        request.Headers.Add("api-key", apiKey);
        request.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

        var response = await _httpClient.SendAsync(request);
        if (!response.IsSuccessStatusCode)
        {
            var errorBody = await response.Content.ReadAsStringAsync();
            throw new Exception($"Brevo failed ({(int)response.StatusCode}): {errorBody}");
        }
    }

    public async Task SendPasswordResetEmailAsync(string toEmail, string resetLink)
    {
       /* var client = new SendGridClient(_apiKey);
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
        await client.SendEmailAsync(msg);*/
    }
}
