using Amazon.DynamoDBv2.DataModel;
using rukpokwufestivalapi.Domain.Entities;
using rukpokwufestivalapi.Features.FestivalEvents.UpdateFestivalEvent;

namespace rukpokwufestivalapi.Features.FestivalEvents.GetFestivalEvent;

public class GetFestivalEventHandlers
{
    private readonly IDynamoDBContext _dbContext;

    public GetFestivalEventHandlers(IDynamoDBContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<List<EventResponse>> GetAllAsync(CancellationToken ct = default)
    {
        var items = await _dbContext
            .ScanAsync<FestivalEvent>(new List<ScanCondition>())
            .GetRemainingAsync(ct);

        return items
            .OrderBy(e => e.CreatedAt)
            .Select(MapToResponse)
            .ToList();
    }

    public async Task<EventResponse?> GetByIdAsync(string id, CancellationToken ct = default)
    {
        var item = await _dbContext.LoadAsync<FestivalEvent>(id, ct);
        return item is null ? null : MapToResponse(item);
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
