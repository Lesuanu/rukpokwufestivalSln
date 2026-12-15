namespace rukpokwufestivalapi.Features.LineUp;



public record SubmitLineupApplicationRequest(
    string RoleType,              // "Performer" | "Vendor"
    string DisplayName,
    string ContactName,
    string Email,
    string Phone,
    string Category,
    string Bio,
    string? ImageUrl,
    string? SocialOrPortfolioUrl
);

public record ReviewLineupApplicationRequest(
    string Status,                // "Approved" | "Rejected" | "Pending"
    string? AssignedSlotOrBooth,
    string? RejectionReason,
    bool? IsHeadlinerOrFeatured
);
