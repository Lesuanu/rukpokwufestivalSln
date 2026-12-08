namespace Application.Organizer.Responses;

public record OrganizerStatsResponse(
    int TotalUsers,
    int TotalApplications,
    int PendingApplications,
    int ApprovedContestants,
    int TotalVotes
);

public record OrganizerApplicationSummaryResponse(
    string Id,
    string? ContestantNumber,
    string FullName,
    string Email,
    string Phone,
    int Age,
    string Category,
    string Status,
    bool IsFeatured,
    int Votes,
    List<string> Images,
    DateTime SubmittedAt
);

public record OrganizerUserSummaryResponse(
    string Id,
    string FirstName,
    string LastName,
    string Email,
    List<string> Roles
);

public record OrganizerOverviewResponse(
    OrganizerStatsResponse Stats,
    List<OrganizerApplicationSummaryResponse> Applications,
    List<OrganizerUserSummaryResponse> Users
);

public record OrganizerActionResponse(
    string Message
);

public record ManageUserRolesResponse(
    string Message,
    List<string> Roles
);
