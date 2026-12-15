namespace rukpokwufestivalapi.Features.Tickets;


public record UpsertTicketTierRequest(
    string? Id,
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
    int MaxPerOrder,
    int DisplayOrder = 1
);

public record AttendeeDto(
    string Id,
    string FullName,
    string Email,
    string Phone,
    int? Age,
    string? Gender,
    bool IsLead
);

public record BuyerDto(
    string FullName,
    string Email,
    string Phone,
    string Country,
    string State,
    string City
);

public record CreateTicketOrderRequest(
    string Tier,
    int Quantity,
    List<AttendeeDto> Attendees,
    BuyerDto Buyer,
    string PaymentMethod,
    string? PromoCode,
    string? Notes
);

public record UpdateTicketOrderStatusRequest(
    string Status
);

