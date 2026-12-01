using Amazon.DynamoDBv2.DataModel;
using rukpokwufestivalapi.Domain.Entities;

namespace rukpokwufestivalapi.Features.PageantEditions;

public class PageantEditionHandler
{
    private readonly IDynamoDBContext _dbContext;

    public PageantEditionHandler(IDynamoDBContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<List<PageantEditionResponse>> GetAllAsync()
    {
        var items = await _dbContext
            .ScanAsync<PageantEdition>(new List<ScanCondition>())
            .GetRemainingAsync();

        return items
            .OrderByDescending(p => p.Year)
            .ThenByDescending(p => p.CreatedAt)
            .Select(MapToResponse)
            .ToList();
    }

    public async Task<PageantEditionResponse?> GetByIdAsync(string id)
    {
        var item = await _dbContext.LoadAsync<PageantEdition>(id);
        return item is null ? null : MapToResponse(item);
    }

    public async Task<PageantEditionResponse> CreateAsync(SavePageantEditionRequest req)
    {
        var edition = new PageantEdition
        {
            Id = Guid.NewGuid().ToString(),
            Title = req.Title.Trim(),
            Category = req.Category,
            Year = req.Year,
            Status = req.Status,
            WinnerName = req.WinnerName?.Trim() ?? string.Empty,
            Hometown = req.Hometown?.Trim() ?? string.Empty,
            Quote = req.Quote?.Trim() ?? string.Empty,
            Summary = req.Summary.Trim(),
            FullStory = req.FullStory.Trim(),
            Achievements = req.Achievements ?? new List<string>(),
            Images = req.Images ?? new List<string>(),
            CreatedAt = DateTime.UtcNow
        };

        await _dbContext.SaveAsync(edition);
        return MapToResponse(edition);
    }

    public async Task<PageantEditionResponse?> UpdateAsync(string id, SavePageantEditionRequest req)
    {
        var existing = await _dbContext.LoadAsync<PageantEdition>(id);
        if (existing is null) return null;

        existing.Title = req.Title.Trim();
        existing.Category = req.Category;
        existing.Year = req.Year;
        existing.Status = req.Status;
        existing.WinnerName = req.WinnerName?.Trim() ?? string.Empty;
        existing.Hometown = req.Hometown?.Trim() ?? string.Empty;
        existing.Quote = req.Quote?.Trim() ?? string.Empty;
        existing.Summary = req.Summary.Trim();
        existing.FullStory = req.FullStory.Trim();
        existing.Achievements = req.Achievements ?? new List<string>();
        existing.Images = req.Images ?? new List<string>();

        await _dbContext.SaveAsync(existing);
        return MapToResponse(existing);
    }

    public async Task<bool> DeleteAsync(string id)
    {
        var existing = await _dbContext.LoadAsync<PageantEdition>(id);
        if (existing is null) return false;

        await _dbContext.DeleteAsync(existing);
        return true;
    }

    private static PageantEditionResponse MapToResponse(PageantEdition p) => new(
        p.Id,
        p.Title,
        p.Category,
        p.Year,
        p.Status,
        p.WinnerName,
        p.Hometown,
        p.Quote,
        p.Summary,
        p.FullStory,
        p.Achievements,
        p.Images,
        p.CreatedAt
    );
}
