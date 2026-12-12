using Amazon.DynamoDBv2.DataModel;
using Microsoft.EntityFrameworkCore;
using rukpokwufestivalapi.Domain.Entities;

namespace rukpokwufestivalapi.Features.FestivalEvents.UpdateFestivalEvent;

public class UpdateFestivalEventHandlers
{
    private readonly IDynamoDBContext _dbContext;

    public UpdateFestivalEventHandlers(IDynamoDBContext dbContext)
    {
        _dbContext = dbContext;
    }
    public async Task<EventActionResponse?> UpdateAsync(string id, UpdateEventRequest request, CancellationToken ct = default)
    {
        var existing = await _dbContext.LoadAsync<FestivalEvent>(id, ct);
        if (existing is null) return null;

        existing.Title = request.Title.Trim();
        existing.Category = string.IsNullOrWhiteSpace(request.Category) ? existing.Category : request.Category.Trim();
        existing.Date = request.Date.Trim();
        existing.Time = request.Time.Trim();
        existing.Venue = request.Venue.Trim();
        existing.Description = request.Description.Trim();
        if (request.Image is not null)
            existing.Image = request.Image.Trim();
        existing.UpdatedAt = DateTime.UtcNow;
        existing.Day = request.Day is >= 1 and <= 3 ? request.Day : existing.Day;

        await _dbContext.SaveAsync(existing, ct);

        return new EventActionResponse(
            Message: "Event updated successfully.",
            Event: MapToResponse(existing)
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
