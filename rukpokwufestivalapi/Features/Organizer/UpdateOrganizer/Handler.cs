using Amazon.DynamoDBv2.DataModel;
using Application.Organizer.Requests;
using Application.Organizer.Responses;
using rukpokwufestivalapi.Domain.Entities;

public class UpdateApplicationStatusHandler
{
    private readonly IDynamoDBContext _dbContext;

    public UpdateApplicationStatusHandler(IDynamoDBContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<OrganizerActionResponse?> HandleAsync(string id, UpdateApplicationStatusRequest request)
    {
        var appItem = await _dbContext.LoadAsync<PageantApplication>(id);
        if (appItem is null) return null;

        var today = DateTime.UtcNow.ToString("yyyy-MM-dd");

        if (!string.IsNullOrWhiteSpace(request.Status))
        {
            var normalized = char.ToUpperInvariant(request.Status.Trim()[0]) + request.Status.Trim()[1..].ToLowerInvariant();
            appItem.Status = normalized;

            if (normalized == "Rejected")
            {
                appItem.RejectionReason = request.Reason?.Trim();
                appItem.RejectionDate = today;
            }
            else if (normalized == "Disqualified")
            {
                appItem.DisqualificationReason = request.Reason?.Trim();
                appItem.DisqualificationDate = today;
            }
            else if (normalized == "Withdrawn")
            {
                appItem.WithdrawalReason = request.Reason?.Trim();
                appItem.WithdrawalDate = today;
            }
        }

        if (request.IsFeatured.HasValue)
            appItem.IsFeatured = request.IsFeatured.Value;

        if (request.IsFinalist.HasValue)
            appItem.IsFinalist = request.IsFinalist.Value;

        if (request.IsWinner.HasValue)
        {
            appItem.IsWinner = request.IsWinner.Value;
            appItem.WinnerTitle = request.IsWinner.Value
                ? (request.WinnerTitle?.Trim() ?? $"{appItem.Category} 2026")
                : null;
        }

        await _dbContext.SaveAsync(appItem);
        return new OrganizerActionResponse($"Updated {appItem.FullName} ({appItem.Status}).");
    }

}
