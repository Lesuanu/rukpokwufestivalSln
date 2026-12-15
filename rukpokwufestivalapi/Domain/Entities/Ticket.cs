using Amazon.DynamoDBv2.DataModel;

namespace Domain.Entities;

[DynamoDBTable("FestivalApp_TicketTiers")]
public class TicketTierEntity
{
    [DynamoDBHashKey]
    public string Id { get; set; } = string.Empty; // "regular", "vip", "premium", "family", "student", "group", or custom slug

    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public string Currency { get; set; } = "₦";
    public string Icon { get; set; } = "🎟️";
    public string Color { get; set; } = "#275b43";
    public List<string> Perks { get; set; } = new();
    public bool Available { get; set; } = true;
    public int Remaining { get; set; }
    public int? MinPerOrder { get; set; }
    public int MaxPerOrder { get; set; } = 10;
    public int DisplayOrder { get; set; } = 1;
}

[DynamoDBTable("FestivalApp_TicketOrders")]
public class TicketOrderEntity
{
    [DynamoDBHashKey]
    public string OrderReference { get; set; } = string.Empty; // e.g. "RUF-TKT-20261212-8392"

    public string Id { get; set; } = string.Empty;
    public string Tier { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal Subtotal { get; set; }
    public decimal ServiceFee { get; set; }
    public decimal Vat { get; set; }
    public decimal Total { get; set; }
    public string Currency { get; set; } = "₦";

    public string AttendeesJson { get; set; } = "[]";
    public string BuyerJson { get; set; } = "{}";
    public string BuyerEmail { get; set; } = string.Empty;

    public string PaymentMethod { get; set; } = "card";
    public string Status { get; set; } = "pending"; // pending, confirmed, cancelled, used, refunded
    public string PurchaseDate { get; set; } = string.Empty;
    public string EventDate { get; set; } = "December 30, 2026 – January 1, 2027";
    public string Venue { get; set; } = "State Primary School Field, Rukpokwu";
    public string? QrCode { get; set; }
    public string? PromoCode { get; set; }
    public decimal Discount { get; set; }
    public string? Notes { get; set; }
}
