namespace rukpokwufestivalapi.Features.Tickets;

public record TicketTierInfoResponse(
    string Id,
    string Name,
    string Description,
    decimal Price,
    string Currency,
    string Icon,
    string Color,
    List<string> Perks,
    bool Available,
    int Remaining,
    int? MinPerOrder,
    int MaxPerOrder
);

public record TicketOrderDto(
    string Id,
    string OrderReference,
    string Tier,
    int Quantity,
    decimal UnitPrice,
    decimal Subtotal,
    decimal ServiceFee,
    decimal Vat,
    decimal Total,
    string Currency,
    List<AttendeeDto> Attendees,
    BuyerDto Buyer,
    string PaymentMethod,
    string Status,
    string PurchaseDate,
    string EventDate,
    string Venue,
    string? QrCode,
    string? PromoCode,
    decimal? Discount,
    string? Notes
);

public record TicketOrderResponse(
    bool Success,
    string Message,
    TicketOrderDto? Order = null,
    Dictionary<string, string>? Errors = null,
    string? PaystackAuthorizationUrl = null
);

public record TicketTierActionResponse(
    bool Success,
    string Message,
    TicketTierInfoResponse? Tier = null
);

