namespace rukpokwufestivalapi.Features.LineUp;


public record LineupApplicationResponse(
    string Id,
    string RoleType,
    string DisplayName,
    string ContactName,
    string Email,
    string Phone,
    string Category,
    string Bio,
    string ImageUrl,
    string? SocialOrPortfolioUrl,
    string? AssignedSlotOrBooth,
    string Status,
    string? RejectionReason,
    bool IsHeadlinerOrFeatured,
    DateTime CreatedAt
);

public record LineupActionResponse(
    bool Success,
    string Message,
    LineupApplicationResponse? Item = null
);
