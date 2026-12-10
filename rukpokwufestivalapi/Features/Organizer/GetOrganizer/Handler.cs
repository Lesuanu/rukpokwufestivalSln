using Amazon.DynamoDBv2.DataModel;
using Application.Organizer.Responses;
using Domain.Entities;
using rukpokwufestivalapi.Domain.Entities;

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