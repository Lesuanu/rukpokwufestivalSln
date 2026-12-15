namespace rukpokwufestivalapi.Features.Vendors;


public record SubmitVendorApplicationRequest(
    string BusinessName,
    string Category,
    string? Website,
    string Description,
    string? ContactName,
    string? Email,
    string? Phone,
    string? LogoOrBannerUrl
);

public record UpdateVendorRequest(
    string BusinessName,
    string Category,
    string? Website,
    string Description,
    string? Phone,
    string? LogoOrBannerUrl
);

public record ReviewVendorRequest(
    string Status,              // "Approved" | "Rejected" | "Pending"
    string? BoothNumber,
    string? PaymentStatus,      // "Paid" | "Unpaid"
    decimal? Price,             // Optional custom stall fee (defaults to 45,000)
    string? StallSize,          // Optional stall size (defaults to "10x10 ft")
    string? RejectionReason,
    bool? IsFeatured
);
