using Amazon.DynamoDBv2.DataModel;
using Microsoft.EntityFrameworkCore;
using rukpokwufestivalapi.Domain.Entities;
using rukpokwufestivalapi.Features.FestivalEvents.CreateFestivalEvent;

namespace rukpokwufestivalapi.Features.FestivalEvents;

public class SeedEventHandler
{
    private readonly IDynamoDBContext _dbContext;

    public SeedEventHandler(IDynamoDBContext dbContext)
    {
        _dbContext = dbContext;
    }
    public async Task<EventActionResponse> SeedAsync(List<CreateEventRequest> defaults, CancellationToken ct = default)
    {
        var existing = await _dbContext
            .ScanAsync<FestivalEvent>(new List<ScanCondition>())
            .GetRemainingAsync(ct);

        var existingTitles = new HashSet<string>(
            existing.Select(e => e.Title.Trim()),
            StringComparer.OrdinalIgnoreCase);

        int addedCount = 0;
        var now = DateTime.UtcNow;

        foreach (var item in defaults)
        {
            if (string.IsNullOrWhiteSpace(item.Title) || existingTitles.Contains(item.Title.Trim()))
                continue;

            var entity = new FestivalEvent
            {
                Id = Guid.NewGuid().ToString(),
                Day = item.Day is >= 1 and <= 3 ? item.Day : 1,
                Title = item.Title.Trim(),
                Category = string.IsNullOrWhiteSpace(item.Category) ? "General" : item.Category.Trim(),
                Date = item.Date.Trim(),
                Time = item.Time.Trim(),
                Venue = item.Venue.Trim(),
                Description = item.Description.Trim(),
                Image = item.Image?.Trim() ?? string.Empty,
                CreatedAt = now.AddSeconds(addedCount),
                UpdatedAt = now,
                Status = "NotStarted",
            };

            await _dbContext.SaveAsync(entity, ct);
            existingTitles.Add(entity.Title);
            addedCount++;
        }

        return new EventActionResponse(
            addedCount == 0
                ? "All default events are already in the database."
                : $"Successfully imported {addedCount} default event(s) into DynamoDB!"
        );
    }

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

}
