namespace rukpokwufestivalapi.Domain.Entities;

using Amazon.DynamoDBv2.DataModel;


[DynamoDBTable("FestivalApp_VendorOrders")]
public class VendorOrder
{
    [DynamoDBHashKey]
    public string Id { get; set; } = string.Empty;

    public string VendorId { get; set; } = string.Empty;
    public string VendorName { get; set; } = string.Empty;
    public string BoothNumber { get; set; } = string.Empty;

    // Vendor Booth Coordinates (Origin)
    public double BoothLatitude { get; set; } = 4.8856;
    public double BoothLongitude { get; set; } = 7.0014;

    // Buyer Details & Ephemeral Live Location (Cleared upon payment)
    public string BuyerName { get; set; } = string.Empty;
    public string BuyerPhone { get; set; } = string.Empty;
    public string? LandmarkNote { get; set; }         // e.g. "Near Main Stage left speaker, wearing red cap"
    public double? BuyerLatitude { get; set; }
    public double? BuyerLongitude { get; set; }
    public bool IsLocationDeleted { get; set; } = false;

    public string ItemSummary { get; set; } = string.Empty; // e.g. "2x Abacha & Fish, 1x Palm Wine"
    public decimal TotalAmount { get; set; }

    // "PendingDelivery" -> "DeliveredAndPaid" | "Cancelled"
    public string Status { get; set; } = "PendingDelivery";
    public string PaymentMethod { get; set; } = "CashOnDelivery"; // "CashOnDelivery" | "TransferOnDelivery"

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAt { get; set; }
}
