using Amazon.DynamoDBv2.DataModel;
using rukpokwufestivalapi.Features.Services;

namespace rukpokwufestivalapi.Features.NewsLetter;

public class NewsletterBroadcastHandler
{
    private readonly IDynamoDBContext _dbContext;
    private readonly IEmailService _emailService;
    private readonly IConfiguration _config;

    public NewsletterBroadcastHandler(
        IDynamoDBContext dbContext,
        IEmailService emailService,
        IConfiguration config)
    {
        _dbContext = dbContext;
        _emailService = emailService;
        _config = config;
    }

    public async Task<List<NewsletterSubscriber>> GetSubscribersAsync()
    {
        var list = await _dbContext.ScanAsync<NewsletterSubscriber>(new List<ScanCondition>()).GetRemainingAsync();
        return list.OrderByDescending(s => s.SubscribedAt).ToList();
    }

    public async Task<BroadcastNewsletterResponse> BroadcastAsync(BroadcastNewsletterRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Subject) || string.IsNullOrWhiteSpace(request.MessageHtml))
            return new BroadcastNewsletterResponse(false, "Subject and message body are required.", 0, 0, 0);

        var subscribers = await GetSubscribersAsync();
        if (subscribers.Count == 0)
            return new BroadcastNewsletterResponse(false, "No newsletter subscribers found yet.", 0, 0, 0);

        var frontendUrl = (_config["Frontend:BaseUrl"] ?? "https://rufest.org").TrimEnd('/');
        var formattedBody = request.MessageHtml.Replace("\n", "<br/>");

        var wrappedHtml = $@"
            <div style='font-family: Arial, sans-serif; max-width: 560px; margin: auto; background: #120d0a; color: #fff; padding: 24px; border-radius: 12px;'>
                <h2 style='color: #ffa62b; margin-top: 0;'>Rukpokwu Cultural Festival (RUFEST)</h2>
                <div style='line-height: 1.7; font-size: 15px;'>
                    {formattedBody}
                </div>
                <hr style='border: none; border-top: 1px solid rgba(255,255,255,0.15); margin: 20px 0;' />
                <p style='font-size: 13px; color: rgba(255,255,255,0.75); margin: 0;'>
                    Dec 30, 2026 – Jan 1, 2027 • State Primary School Field, Rukpokwu
                </p>
                <p style='margin-top: 14px;'>
                    <a href='{frontendUrl}/tickets' style='display: inline-block; background: #f97316; color: #fff; padding: 10px 18px; border-radius: 8px; text-decoration: none; font-weight: bold;'>
                        Get Festival Passes
                    </a>
                </p>
            </div>";

        int sent = 0;
        int failed = 0;

        foreach (var sub in subscribers)
        {
            if (string.IsNullOrWhiteSpace(sub.Email)) continue;

            try
            {
                await _emailService.SendEmailAsync(sub.Email, request.Subject.Trim(), wrappedHtml);
                sent++;
            }
            catch
            {
                failed++;
            }
        }

        return new BroadcastNewsletterResponse(
            Success: true,
            Message: $"Broadcast complete: sent to {sent} of {subscribers.Count} subscriber(s).",
            TotalSubscribers: subscribers.Count,
            SentCount: sent,
            FailedCount: failed
        );
    }
}