using Amazon.DynamoDBv2.DataModel;
using rukpokwufestivalapi.Features.Services;


namespace rukpokwufestivalapi.Features.NewsLetter;
public class SubscribeNewsletterHandler
{
    private readonly IDynamoDBContext _dbContext;
    private readonly IEmailService _emailService;
    private readonly IConfiguration _config;

    public SubscribeNewsletterHandler(
        IDynamoDBContext dbContext,
        IEmailService emailService,
        IConfiguration config)
    {
        _dbContext = dbContext;
        _emailService = emailService;
        _config = config;
    }

    public async Task<SubscribeResponse> HandleAsync(SubscribeRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || !request.Email.Contains('@'))
            throw new ArgumentException("Invalid email address.");

        var cleanEmail = request.Email.Trim().ToLowerInvariant();

        var subscriber = new NewsletterSubscriber
        {
            Email = cleanEmail,
            SubscribedAt = DateTime.UtcNow
        };

        await _dbContext.SaveAsync(subscriber);

        var frontendUrl = (_config["Frontend:BaseUrl"] ?? "https://rufest.org").TrimEnd('/');

        try
        {
            await _emailService.SendEmailAsync(
                to: cleanEmail,
                subject: "Welcome to RUFEST 2026/2027 Updates! 🎉",
                htmlBody: $@"
                    <div style='font-family: Arial, sans-serif; max-width: 540px; margin: auto; background: #120d0a; color: #fff; padding: 24px; border-radius: 12px;'>
                        <h2 style='color: #ffa62b; margin-top: 0;'>You're on the RUFEST Insider List!</h2>
                        <p>Thank you for subscribing to updates for the <strong>Rukpokwu Cultural Festival (RUFEST)</strong>.</p>
                        <p>You'll be the first to hear about:</p>
                        <ul style='line-height: 1.7; padding-left: 18px;'>
                            <li>Pageant contestant voting & live rankings</li>
                            <li>Headliner announcements & full event schedule</li>
                            <li>Early-bird ticket releases & VIP access</li>
                        </ul>
                        <p style='margin-top: 1.25rem;'>
                            <strong>Dates:</strong> December 30, 2026 – January 1, 2027<br/>
                            <strong>Venue:</strong> State Primary School Field, Rukpokwu
                        </p>
                        <p style='margin-top: 1.25rem;'>
                            <a href='{frontendUrl}/tickets' style='display: inline-block; background: #f97316; color: #fff; padding: 10px 18px; border-radius: 8px; text-decoration: none; font-weight: bold;'>
                                Explore Festival Passes
                            </a>
                        </p>
                    </div>"
            );
        }
        catch
        {
            // Keep subscription successful even if email delivery has a temporary hiccup
        }

        return new SubscribeResponse("Thank you for subscribing to RUFEST updates!");
    }
}
