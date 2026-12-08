using Amazon.DynamoDBv2.DataModel;
using Application.Organizer.Requests;
using Application.Organizer.Responses;
using Domain.Entities;
using Microsoft.AspNetCore.Identity;
using rukpokwufestivalapi.Domain.Entities;

namespace Application.Organizer.Handlers;

public class GetOrganizerOverviewHandler
{
    private readonly IDynamoDBContext _dbContext;

    public GetOrganizerOverviewHandler(IDynamoDBContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<OrganizerOverviewResponse> HandleAsync()
    {
        var allApps = (await _dbContext.ScanAsync<PageantApplication>(new List<ScanCondition>()).GetRemainingAsync())
            .Where(a => a.Id != "COUNTER_CONTESTANT_NUMBER")
            .OrderByDescending(a => a.SubmittedAt)
            .ToList();

        var allUsers = await _dbContext.ScanAsync<ApplicationUser>(new List<ScanCondition>()).GetRemainingAsync();

        var stats = new OrganizerStatsResponse(
            TotalUsers: allUsers.Count,
            TotalApplications: allApps.Count,
            PendingApplications: allApps.Count(a => string.Equals(a.Status, "Pending", StringComparison.OrdinalIgnoreCase)),
            ApprovedContestants: allApps.Count(a => string.Equals(a.Status, "Approved", StringComparison.OrdinalIgnoreCase)),
            TotalVotes: allApps.Sum(a => a.Votes)
        );

        var applications = allApps.Select(a => new OrganizerApplicationSummaryResponse(
            Id: a.Id,
            ContestantNumber: a.ContestantNumber,
            FullName: a.FullName,
            Email: a.Email,
            Phone: a.Phone,
            Age: a.Age,
            Category: a.Category,
            Status: string.IsNullOrWhiteSpace(a.Status) ? "Pending" : a.Status,
            IsFeatured: a.IsFeatured,
            Votes: a.Votes,
            Images: a.Images ?? new List<string>(),
            SubmittedAt: a.SubmittedAt
        )).ToList();

        var users = allUsers.Select(u => new OrganizerUserSummaryResponse(
            Id: u.Id,
            FirstName: u.FirstName ?? string.Empty,
            LastName: u.LastName ?? string.Empty,
            Email: u.Email ?? string.Empty,
            Roles: u.Roles ?? new List<string>()
        )).ToList();

        return new OrganizerOverviewResponse(stats, applications, users);
    }
}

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

public class DeleteApplicationHandler
{
    private readonly IDynamoDBContext _dbContext;

    public DeleteApplicationHandler(IDynamoDBContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<OrganizerActionResponse?> HandleAsync(string id)
    {
        var appItem = await _dbContext.LoadAsync<PageantApplication>(id);
        if (appItem is null) return null;

        await _dbContext.DeleteAsync(appItem);
        return new OrganizerActionResponse($"Deleted {appItem.FullName}'s application.");
    }
}

public class ManageUserRolesHandler
{
    private readonly UserManager<ApplicationUser> _userManager;

    public ManageUserRolesHandler(UserManager<ApplicationUser> userManager)
    {
        _userManager = userManager;
    }

    public async Task<ManageUserRolesResponse?> HandleAsync(string userId, ManageUserRolesRequest request)
    {
        var targetUser = await _userManager.FindByIdAsync(userId);
        if (targetUser is null) return null;

        var normalizedRoles = request.Roles
            .Select(r => char.ToUpperInvariant(r.Trim()[0]) + r.Trim()[1..].ToLowerInvariant())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (normalizedRoles.Count == 0)
        {
            normalizedRoles.Add("Attendee");
        }

        targetUser.Roles = normalizedRoles;
        await _userManager.UpdateAsync(targetUser);

        return new ManageUserRolesResponse(
            Message: $"Updated roles for {targetUser.Email}.",
            Roles: targetUser.Roles
        );
    }
}
