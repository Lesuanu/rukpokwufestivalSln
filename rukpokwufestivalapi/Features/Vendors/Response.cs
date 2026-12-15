namespace rukpokwufestivalapi.Features.Vendors;

public record VendorResponse(
    string Id,
    string UserId,
    string ContactName,
    string Email,
    string Phone,
    string BusinessName,
    string Category,
    string? Website,
    string Description,
    string? LogoOrBannerUrl,
    string BoothNumber,
    string Status,
    string PaymentStatus,
    string? RejectionReason,
    bool IsFeatured,
    DateTime CreatedAt
);

public record VendorActionResponse(
    bool Success,
    string Message,
    VendorResponse? Vendor = null
);
