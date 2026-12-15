namespace rukpokwufestivalapi.Domain.Entities;

using Amazon.DynamoDBv2.DataModel;

[DynamoDBTable("FestivalApp_LineupApplications")]
public class LineupApplication
{
    [DynamoDBHashKey]
    public string Id { get; set; } = string.Empty;

    // "Performer" or "Vendor"
    public string RoleType { get; set; } = "Performer";

    // Performer stage name OR Vendor business/brand name
    public string DisplayName { get; set; } = string.Empty;
    public string ContactName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;

    // Performer: "Afrobeats", "Traditional Dance", "Comedy", "DJ"
    // Vendor: "Food & Drinks", "Fashion & Crafts", "Art & Merch", "Tech & Lifestyle"
    public string Category { get; set; } = string.Empty;

    public string Bio { get; set; } = string.Empty;
    public string ImageUrl { get; set; } = string.Empty;
    public string? SocialOrPortfolioUrl { get; set; }

    // Logistics assigned by Organizer upon approval
    // Performer: e.g. "Day 2 — 7:30 PM (Main Stage)"
    // Vendor: e.g. "Food Court Booth #B4"
    public string? AssignedSlotOrBooth { get; set; }

    // "Pending", "Approved", "Rejected"
    public string Status { get; set; } = "Pending";
    public string? RejectionReason { get; set; }
    public bool IsHeadlinerOrFeatured { get; set; } = false;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
