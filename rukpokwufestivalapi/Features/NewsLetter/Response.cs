namespace rukpokwufestivalapi.Features.NewsLetter;



public record BroadcastNewsletterResponse(
    bool Success,
    string Message,
    int TotalSubscribers,
    int SentCount,
    int FailedCount
);