namespace rukpokwufestivalapi.Features.Contestants;

public record CreateOrUpdateContestantRequest(
    string Name,
    int Age,
    string Title,
    string Category,
    string Description,
    List<string> Images,
    string? ContestantNumber,
    string? Hometown,
    string? Talent,
    string? Quote,
    string? SocialHandle,
    bool IsFeatured
);
