namespace Application.Features.Authentication.PromoteOrganizer;

public record PromoteOrganizerResponse(
    bool Success,
    string Message,
    string? Email = null,
    IList<string>? Roles = null
);
