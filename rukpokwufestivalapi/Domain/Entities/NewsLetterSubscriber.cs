using Amazon.DynamoDBv2.DataModel;

public record SubscribeRequest(string Email);
public record SubscribeResponse(string Message);

[DynamoDBTable("FestivalApp_NewsletterSubscribers")]
public class NewsletterSubscriber
{
    [DynamoDBHashKey]
    public string Email { get; set; } = string.Empty;
    public DateTime SubscribedAt { get; set; } = DateTime.UtcNow;
}