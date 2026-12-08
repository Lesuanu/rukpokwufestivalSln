namespace Application.Organizer.Requests;

public record UpdateApplicationStatusRequest(
    string? Status,
    string? Reason,
    bool? IsFeatured,
    bool? IsFinalist,
    bool? IsWinner,
    string? WinnerTitle
);

public record ManageUserRolesRequest(
    List<string> Roles
);
