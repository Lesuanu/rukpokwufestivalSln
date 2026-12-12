using Amazon.DynamoDBv2.DataModel;
using rukpokwufestivalapi.Domain.Entities;
using rukpokwufestivalapi.Features.FestivalEvents.UpdateFestivalEvent;

namespace rukpokwufestivalapi.Features.FestivalEvents.CreateFestivalEvent;

public class CreateFestivalEventHandlers
{
    private readonly IDynamoDBContext _dbContext;

    public CreateFestivalEventHandlers(IDynamoDBContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<EventActionResponse> CreateAsync(CreateEventRequest request, CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        var entity = new FestivalEvent
        {
            Id = Guid.NewGuid().ToString(),
            Title = request.Title.Trim(),
            Category = string.IsNullOrWhiteSpace(request.Category) ? "General" : request.Category.Trim(),
            Date = request.Date.Trim(),
            Time = request.Time.Trim(),
            Venue = request.Venue.Trim(),
            Description = request.Description.Trim(),
            Image = request.Image?.Trim() ?? string.Empty,
            CreatedAt = now,
            UpdatedAt = now,
            Day = request.Day is >= 1 and <= 3 ? request.Day : 1,
            Status = "NotStarted",
        };

        await _dbContext.SaveAsync(entity, ct);

        return new EventActionResponse(
            Message: "Event created successfully.",
            Event: MapToResponse(entity)
        );
    }

    private static EventResponse MapToResponse(FestivalEvent e) => new(
        Id: e.Id,
        Title: e.Title,
        Category: e.Category,
        Date: e.Date,
        Time: e.Time,
        Venue: e.Venue,
        Description: e.Description,
        Image: e.Image,
        CreatedAt: e.CreatedAt,
        UpdatedAt: e.UpdatedAt,
        Day: e.Day,
        Status: FestivalEvent.ResolveStatus(e)
    );
}