using rukpokwufestivalapi.Features.FestivalEvents.UpdateFestivalEvent;

namespace rukpokwufestivalapi.Features.FestivalEvents.CreateFestivalEvent;


public record FestivalEventResponse(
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
    int Day
);

public record EventActionResponse(
    string Message,
    EventResponse? Event = null,
    int Day = 1
);