namespace rukpokwufestivalapi.Features.Pageants.UpdateApplication;

public record UpdatePageantApplicationRequest(
    string Category,
    string FullName,
    string Email,
    string Phone,
    int Age,
    string Statement,
    List<string>? Images,
    string? Hometown,
    string? Talent,
    string? Quote,
    string? SocialHandle
);