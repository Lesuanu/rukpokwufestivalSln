namespace rukpokwufestivalapi.Features.Vendors.VendorsOrder;

public record PlaceVendorOrderRequest(
    string VendorId,
    string BuyerName,
    string BuyerPhone,
    string ItemSummary,
    decimal TotalAmount,
    double BuyerLatitude,
    double BuyerLongitude,
    string? LandmarkNote,
    string PaymentMethod = "CashOnDelivery"
);

public record UpdateBuyerLocationRequest(
    double BuyerLatitude,
    double BuyerLongitude,
    string? LandmarkNote
);