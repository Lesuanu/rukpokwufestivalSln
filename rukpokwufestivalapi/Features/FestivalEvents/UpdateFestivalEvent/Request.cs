namespace rukpokwufestivalapi.Features.FestivalEvents.UpdateFestivalEvent;

public record UpdateEventRequest(
    string Title,
    string? Category,
    string Date,
    string Time,
    string Venue,
    string Description,
    string? Image,
    int Day = 1
);