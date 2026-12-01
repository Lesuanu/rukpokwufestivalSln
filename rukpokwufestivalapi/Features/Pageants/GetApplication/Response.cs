namespace rukpokwufestivalapi.Features.Pageants.GetApplications;

public record GetPageantApplicationResponse(
    string Id,
    string UserId,
    string Category,
    string FullName,
    string Email,
    string Phone,
    int Age,
    string Statement,
    DateTime SubmittedAt,
    List<string> Images
);
