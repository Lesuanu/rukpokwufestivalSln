namespace rukpokwufestivalapi.Features.FestivalEvents.CreateFestivalEvent;

public record CreateEventRequest(
    string Title,
    string? Category,
    string Date,
    string Time,
    string Venue,
    string Description,
    string? Image,
    int Day = 1
);