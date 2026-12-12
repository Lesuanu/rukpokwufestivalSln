using Amazon.DynamoDBv2.DataModel;
using Microsoft.EntityFrameworkCore;
using rukpokwufestivalapi.Domain.Entities;
using rukpokwufestivalapi.Features.FestivalEvents.UpdateFestivalEvent;

namespace rukpokwufestivalapi.Features.FestivalEvents.DeleteFestivalEvent;

public class DeleteFestivalEventHandlers
{
    private readonly IDynamoDBContext _dbContext;

    public DeleteFestivalEventHandlers(IDynamoDBContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<EventActionResponse?> DeleteAsync(string id, CancellationToken ct = default)
    {
        var existing = await _dbContext.LoadAsync<FestivalEvent>(id, ct);
        if (existing is null) return null;

        await _dbContext.DeleteAsync(existing, ct);

        return new EventActionResponse($"Deleted event \"{existing.Title}\".");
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
