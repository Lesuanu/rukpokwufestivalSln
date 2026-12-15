using Amazon.DynamoDBv2.DataModel;

namespace rukpokwufestivalapi.Domain.Entities;

[DynamoDBTable("FestivalApp_Vendors")]
public class VendorApplication
{
    [DynamoDBHashKey]
    public string Id { get; set; } = string.Empty;

    public string UserId { get; set; } = string.Empty;
    public string ContactName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;

    public string BusinessName { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string? Website { get; set; }
    public string Description { get; set; } = string.Empty;

    public string? LogoOrBannerUrl { get; set; }
    public string BoothNumber { get; set; } = string.Empty;
    public string Status { get; set; } = "Pending";         // Pending, Approved, Rejected
    public string PaymentStatus { get; set; } = "Unpaid";   // Paid, Unpaid
    public string? RejectionReason { get; set; }
    public bool IsFeatured { get; set; } = false;
    public string StallSize { get; set; } = "10x10 ft";
    public decimal Price { get; set; } = 45000m;
    public double? BoothLatitude { get; set; }
    public double? BoothLongitude { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}