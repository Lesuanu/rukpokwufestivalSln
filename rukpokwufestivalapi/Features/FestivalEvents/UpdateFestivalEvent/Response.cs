namespace rukpokwufestivalapi.Features.FestivalEvents.UpdateFestivalEvent;


public record EventResponse(
    string Id,
    string Title,
    string Category,
    string Date,
    string Time,
    string Venue,
    string Description,
    string Image,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    int Day,
    string Status);

public record EventActionResponse(
    string Message,
    EventResponse? Event = null,
    int Day = 1
);