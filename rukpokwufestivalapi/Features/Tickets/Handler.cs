using Amazon.DynamoDBv2.DataModel;
using Domain.Entities;
using rukpokwufestivalapi.Features.Services;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace rukpokwufestivalapi.Features.Tickets;

public static class TicketMapper
{
    public static TicketTierInfoResponse ToTierResponse(TicketTierEntity t) => new(
        Id: t.Id,
        Name: t.Name,
        Description: t.Description,
        Price: t.Price,
        Currency: string.IsNullOrWhiteSpace(t.Currency) ? "₦" : t.Currency,
        Icon: string.IsNullOrWhiteSpace(t.Icon) ? "🎟️" : t.Icon,
        Color: string.IsNullOrWhiteSpace(t.Color) ? "#275b43" : t.Color,
        Perks: t.Perks ?? new List<string>(),
        Available: t.Available && t.Remaining > 0,
        Remaining: t.Remaining,
        MinPerOrder: t.MinPerOrder,
        MaxPerOrder: t.MaxPerOrder
    );

    public static TicketOrderDto ToOrderDto(TicketOrderEntity o) => new(
        Id: o.Id,
        OrderReference: o.OrderReference,
        Tier: o.Tier,
        Quantity: o.Quantity,
        UnitPrice: o.UnitPrice,
        Subtotal: o.Subtotal,
        ServiceFee: o.ServiceFee,
        Vat: o.Vat,
        Total: o.Total,
        Currency: o.Currency,
        Attendees: JsonSerializer.Deserialize<List<AttendeeDto>>(o.AttendeesJson) ?? new(),
        Buyer: JsonSerializer.Deserialize<BuyerDto>(o.BuyerJson) ?? new BuyerDto("", "", "", "", "", ""),
        PaymentMethod: o.PaymentMethod,
        Status: o.Status,
        PurchaseDate: o.PurchaseDate,
        EventDate: o.EventDate,
        Venue: o.Venue,
        QrCode: o.QrCode,
        PromoCode: o.PromoCode,
        Discount: o.Discount,
        Notes: o.Notes
    );
}

// =========================================================
// TICKET TIER CRUD HANDLERS (ORGANIZER + PUBLIC)
// =========================================================

public class TicketTierHandlers
{
    private readonly IDynamoDBContext _dbContext;

    public TicketTierHandlers(IDynamoDBContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<List<TicketTierInfoResponse>> GetAllAsync(bool includeUnavailable = false)
    {
        var all = await _dbContext.ScanAsync<TicketTierEntity>(new List<ScanCondition>()).GetRemainingAsync();
        return all
            .Where(t => includeUnavailable || t.Available)
            .OrderBy(t => t.DisplayOrder)
            .ThenBy(t => t.Price)
            .Select(TicketMapper.ToTierResponse)
            .ToList();
    }

    public async Task<TicketTierActionResponse> CreateAsync(UpsertTicketTierRequest req)
    {
        var slug = !string.IsNullOrWhiteSpace(req.Id)
            ? req.Id.Trim().ToLowerInvariant()
            : req.Name.Trim().ToLowerInvariant().Replace(" ", "-");

        var entity = new TicketTierEntity
        {
            Id = slug,
            Name = req.Name.Trim(),
            Description = req.Description.Trim(),
            Price = req.Price,
            Currency = string.IsNullOrWhiteSpace(req.Currency) ? "₦" : req.Currency.Trim(),
            Icon = string.IsNullOrWhiteSpace(req.Icon) ? "🎟️" : req.Icon.Trim(),
            Color = string.IsNullOrWhiteSpace(req.Color) ? "#275b43" : req.Color.Trim(),
            Perks = req.Perks.Where(p => !string.IsNullOrWhiteSpace(p)).Select(p => p.Trim()).ToList(),
            Available = req.Available,
            Remaining = req.Remaining,
            MinPerOrder = req.MinPerOrder,
            MaxPerOrder = req.MaxPerOrder,
            DisplayOrder = req.DisplayOrder
        };

        await _dbContext.SaveAsync(entity);
        return new TicketTierActionResponse(true, $"Created tier '{entity.Name}'.", TicketMapper.ToTierResponse(entity));
    }

    public async Task<TicketTierActionResponse?> UpdateAsync(string id, UpsertTicketTierRequest req)
    {
        var entity = await _dbContext.LoadAsync<TicketTierEntity>(id);
        if (entity is null) return null;

        entity.Name = req.Name.Trim();
        entity.Description = req.Description.Trim();
        entity.Price = req.Price;
        entity.Currency = string.IsNullOrWhiteSpace(req.Currency) ? entity.Currency : req.Currency.Trim();
        entity.Icon = string.IsNullOrWhiteSpace(req.Icon) ? entity.Icon : req.Icon.Trim();
        entity.Color = string.IsNullOrWhiteSpace(req.Color) ? entity.Color : req.Color.Trim();
        entity.Perks = req.Perks.Where(p => !string.IsNullOrWhiteSpace(p)).Select(p => p.Trim()).ToList();
        entity.Available = req.Available;
        entity.Remaining = req.Remaining;
        entity.MinPerOrder = req.MinPerOrder;
        entity.MaxPerOrder = req.MaxPerOrder;
        entity.DisplayOrder = req.DisplayOrder;

        await _dbContext.SaveAsync(entity);
        return new TicketTierActionResponse(true, $"Updated tier '{entity.Name}'.", TicketMapper.ToTierResponse(entity));
    }

    public async Task<TicketTierActionResponse?> DeleteAsync(string id)
    {
        var entity = await _dbContext.LoadAsync<TicketTierEntity>(id);
        if (entity is null) return null;

        await _dbContext.DeleteAsync(entity);
        return new TicketTierActionResponse(true, $"Deleted tier '{entity.Name}'.");
    }

    public async Task<TicketTierActionResponse> SeedDefaultsAsync()
    {
        var existing = await _dbContext.ScanAsync<TicketTierEntity>(new List<ScanCondition>()).GetRemainingAsync();
        if (existing.Count > 0)
            return new TicketTierActionResponse(true, "Ticket tiers are already seeded.");

        var defaults = new List<TicketTierEntity>
        {
            new() { Id = "regular", Name = "Regular Pass", Description = "Full access to all festival days", Price = 3000, Icon = "🎟️", Color = "#275b43", Remaining = 5000, MaxPerOrder = 10, DisplayOrder = 1, Perks = new() { "Access to all 3 festival days", "Cultural performances", "Food court access", "General seating" } },
            new() { Id = "vip", Name = "VIP Pass", Description = "Premium festival experience", Price = 15000, Icon = "⭐", Color = "#c89d52", Remaining = 500, MaxPerOrder = 6, DisplayOrder = 2, Perks = new() { "Everything in Regular", "Front-row seating", "VIP lounge access", "Complimentary drinks", "Priority entry" } },
            new() { Id = "premium", Name = "Premium Pass", Description = "The ultimate festival package", Price = 50000, Icon = "💎", Color = "#7d7d99", Remaining = 50, MaxPerOrder = 4, DisplayOrder = 3, Perks = new() { "Everything in VIP", "Backstage access", "Meet & greet with performers", "Exclusive festival merch", "Premium parking", "Dedicated concierge" } },
            new() { Id = "family", Name = "Family Pack", Description = "For the whole family (2 adults + 3 kids)", Price = 10000, Icon = "👨‍👩‍👧‍👦", Color = "#ff6b4a", Remaining = 200, MaxPerOrder = 2, DisplayOrder = 4, Perks = new() { "5 passes (2 adults + 3 children)", "Family zone seating", "Kids activities access", "Family photo session" } },
            new() { Id = "student", Name = "Student Pass", Description = "Valid student ID required at entry", Price = 1500, Icon = "🎓", Color = "#4CAF50", Remaining = 3000, MaxPerOrder = 5, DisplayOrder = 5, Perks = new() { "Access to all 3 festival days", "Student zone", "Must present valid student ID" } },
            new() { Id = "group", Name = "Group Pass", Description = "For groups of 10 or more", Price = 25000, Icon = "👥", Color = "#2196F3", Remaining = 100, MinPerOrder = 1, MaxPerOrder = 10, DisplayOrder = 6, Perks = new() { "10 passes included", "Group seating area", "Group photo session", "Custom group name on banner" } }
        };

        foreach (var item in defaults)
            await _dbContext.SaveAsync(item);

        return new TicketTierActionResponse(true, $"Seeded {defaults.Count} default ticket tiers.");
    }
}

// =========================================================
// TICKET ORDER HANDLERS (BUYERS + ORGANIZER MANAGEMENT)
// =========================================================

public class TicketOrderHandlers
{
    private readonly IDynamoDBContext _dbContext;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _config;
    private readonly IEmailService _emailService;

    public TicketOrderHandlers(
        IDynamoDBContext dbContext,
        IHttpClientFactory httpClientFactory,
        IConfiguration config, 
        IEmailService emailService)
    {
        _dbContext = dbContext;
        _httpClientFactory = httpClientFactory;
        _config = config;
        _emailService = emailService;
    }

    public async Task<(int StatusCode, TicketOrderResponse Body)> CreateOrderAsync(CreateTicketOrderRequest req)
    {
        var tier = await _dbContext.LoadAsync<TicketTierEntity>(req.Tier.Trim().ToLowerInvariant());
        if (tier is null || !tier.Available)
            return (404, new TicketOrderResponse(false, "Selected ticket tier is unavailable."));

        if (tier.Remaining < req.Quantity)
            return (400, new TicketOrderResponse(false, $"Only {tier.Remaining} ticket(s) remaining for {tier.Name}."));

        if (req.Quantity > tier.MaxPerOrder)
            return (400, new TicketOrderResponse(false, $"Maximum {tier.MaxPerOrder} ticket(s) allowed per order."));

        var subtotal = tier.Price * req.Quantity;
        var discount = 0m;
        var discountedSubtotal = Math.Max(0m, subtotal - discount);
        var serviceFee = Math.Round(discountedSubtotal * 0.025m, 0, MidpointRounding.AwayFromZero);
        var vat = Math.Round((discountedSubtotal + serviceFee) * 0.075m, 0, MidpointRounding.AwayFromZero);
        var total = discountedSubtotal + serviceFee + vat;

        var orderRef = $"RUF-TKT-{DateTime.UtcNow:yyyyMMdd}-{Random.Shared.Next(1000, 9999)}";
        var isCash = string.Equals(req.PaymentMethod, "cash_on_arrival", StringComparison.OrdinalIgnoreCase);

        var orderEntity = new TicketOrderEntity
        {
            Id = Guid.NewGuid().ToString(),
            OrderReference = orderRef,
            Tier = tier.Id,
            Quantity = req.Quantity,
            UnitPrice = tier.Price,
            Subtotal = subtotal,
            ServiceFee = serviceFee,
            Vat = vat,
            Total = total,
            Currency = tier.Currency,
            AttendeesJson = JsonSerializer.Serialize(req.Attendees),
            BuyerJson = JsonSerializer.Serialize(req.Buyer),
            BuyerEmail = req.Buyer.Email.Trim().ToLowerInvariant(),
            PaymentMethod = req.PaymentMethod.Trim().ToLowerInvariant(),
            Status = isCash ? "confirmed" : "pending",
            PurchaseDate = DateTime.UtcNow.ToString("O"),
            QrCode = $"RUFEST-PASS:{orderRef}",
            PromoCode = req.PromoCode?.Trim(),
            Discount = discount,
            Notes = req.Notes?.Trim()
        };

        await _dbContext.SaveAsync(orderEntity);

        // Deduct remaining inventory immediately for cash_on_arrival
        if (isCash)
        {
            tier.Remaining = Math.Max(0, tier.Remaining - req.Quantity);
            await _dbContext.SaveAsync(tier);
            return (201, new TicketOrderResponse(true, "Ticket order confirmed!", TicketMapper.ToOrderDto(orderEntity)));
        }

        // Initialize Paystack checkout for online payment
        var secretKey = _config["Paystack:SecretKey"];
        string? authUrl = null;

        if (!string.IsNullOrWhiteSpace(secretKey) && total > 0)
        {
            var frontendUrl = (_config["Frontend:BaseUrl"] ?? "https://rufest.org").TrimEnd('/');
            var client = _httpClientFactory.CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", secretKey);

            var paystackPayload = new
            {
                email = orderEntity.BuyerEmail,
                amount = (long)(total * 100), // Naira to Kobo
                currency = "NGN",
                reference = orderRef,
                callback_url = $"{frontendUrl}/tickets?reference={orderRef}",
                channels = new[] { "bank_transfer", "bank", "ussd", "qr", "card" },
                metadata = new
                {
                    type = "ticket_order",
                    orderReference = orderRef,
                    tierId = tier.Id,
                    quantity = req.Quantity
                }
            };

            var res = await client.PostAsJsonAsync("https://api.paystack.co/transaction/initialize", paystackPayload);
            if (res.IsSuccessStatusCode)
            {
                using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
                authUrl = doc.RootElement.GetProperty("data").GetProperty("authorization_url").GetString();
            }
        }

        return (201, new TicketOrderResponse(
            Success: true,
            Message: "Ticket order created. Proceed to payment.",
            Order: TicketMapper.ToOrderDto(orderEntity),
            PaystackAuthorizationUrl: authUrl
        ));
    }

    public async Task<TicketOrderDto?> GetByReferenceAsync(string orderReference)
    {
        var order = await _dbContext.LoadAsync<TicketOrderEntity>(orderReference);
        return order is null ? null : TicketMapper.ToOrderDto(order);
    }

    public async Task<List<TicketOrderDto>> GetByEmailAsync(string email)
    {
        var all = await _dbContext.ScanAsync<TicketOrderEntity>(new List<ScanCondition>()).GetRemainingAsync();
        return all
            .Where(o => string.Equals(o.BuyerEmail, email.Trim(), StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(o => o.PurchaseDate)
            .Select(TicketMapper.ToOrderDto)
            .ToList();
    }

    public async Task<List<TicketOrderDto>> GetAllOrdersAsync()
    {
        var all = await _dbContext.ScanAsync<TicketOrderEntity>(new List<ScanCondition>()).GetRemainingAsync();
        return all.OrderByDescending(o => o.PurchaseDate).Select(TicketMapper.ToOrderDto).ToList();
    }

    public async Task<TicketOrderResponse> CancelOrderAsync(string orderReference)
    {
        var order = await _dbContext.LoadAsync<TicketOrderEntity>(orderReference);
        if (order is null)
            return new TicketOrderResponse(false, "Ticket order not found.");

        if (order.Status is "used" or "cancelled")
            return new TicketOrderResponse(false, $"Cannot cancel a ticket that is already {order.Status}.");

        if (order.Status == "confirmed")
        {
            var tier = await _dbContext.LoadAsync<TicketTierEntity>(order.Tier);
            if (tier is not null)
            {
                tier.Remaining += order.Quantity;
                await _dbContext.SaveAsync(tier);
            }
        }

        order.Status = "cancelled";
        await _dbContext.SaveAsync(order);
        return new TicketOrderResponse(true, "Order cancelled.", TicketMapper.ToOrderDto(order));
    }

    public async Task<TicketOrderResponse?> UpdateStatusAsync(string orderReference, string newStatus)
    {
        var order = await _dbContext.LoadAsync<TicketOrderEntity>(orderReference);
        if (order is null) return null;

        var normalized = newStatus.Trim().ToLowerInvariant();
        if (normalized == "used")
        {
            if (order.Status == "used")
                return new TicketOrderResponse(false, $"ALREADY USED: Ticket {orderReference} was already checked in!", TicketMapper.ToOrderDto(order));

            if (order.Status != "confirmed")
                return new TicketOrderResponse(false, $"Cannot check in ticket with status '{order.Status}'.", TicketMapper.ToOrderDto(order));
        }

        if (normalized == "confirmed" && order.Status != "confirmed")
        {
            var tier = await _dbContext.LoadAsync<TicketTierEntity>(order.Tier);
            if (tier is not null)
            {
                tier.Remaining = Math.Max(0, tier.Remaining - order.Quantity);
                await _dbContext.SaveAsync(tier);
            }
        }

        order.Status = normalized;
        await _dbContext.SaveAsync(order);
        return new TicketOrderResponse(true, $"Order {orderReference} updated to {normalized}.", TicketMapper.ToOrderDto(order));
    }

    public async Task<TicketOrderResponse> VerifyOrderPaymentAsync(string orderReference)
    {
        var order = await _dbContext.LoadAsync<TicketOrderEntity>(orderReference);
        if (order is null)
            return new TicketOrderResponse(false, "Ticket order not found.");

        // Idempotent: if already confirmed (e.g., webhook ran first), return 200 OK immediately
        if (string.Equals(order.Status, "confirmed", StringComparison.OrdinalIgnoreCase))
        {
            return new TicketOrderResponse(
                true,
                "Your ticket order is already confirmed!",
                TicketMapper.ToOrderDto(order));
        }

        var secretKey = _config["Paystack:SecretKey"];
        if (string.IsNullOrWhiteSpace(secretKey))
            return new TicketOrderResponse(false, "Paystack secret key is not configured.");

        var client = _httpClientFactory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", secretKey);

        var verifyRes = await client.GetAsync(
            $"https://api.paystack.co/transaction/verify/{Uri.EscapeDataString(orderReference)}");

        if (!verifyRes.IsSuccessStatusCode)
            return new TicketOrderResponse(false, "Could not verify payment with Paystack.");

        using var doc = JsonDocument.Parse(await verifyRes.Content.ReadAsStringAsync());
        var data = doc.RootElement.GetProperty("data");
        var status = data.GetProperty("status").GetString();
        var amountKobo = data.GetProperty("amount").GetInt64();
        var expectedKobo = (long)(order.Total * 100);

        if (!string.Equals(status, "success", StringComparison.OrdinalIgnoreCase) || amountKobo < expectedKobo)
            return new TicketOrderResponse(false, "Payment is not completed or amount mismatch.");

        // Deduct remaining inventory
        var tier = await _dbContext.LoadAsync<TicketTierEntity>(order.Tier);
        if (tier is not null)
        {
            tier.Remaining = Math.Max(0, tier.Remaining - order.Quantity);
            await _dbContext.SaveAsync(tier);
        }

        order.Status = "confirmed";
        await _dbContext.SaveAsync(order);

        var dto = TicketMapper.ToOrderDto(order);

        // Send confirmation + QR pass email via SendGrid
        try
        {
            var frontendUrl = (_config["Frontend:BaseUrl"] ?? "https://rufest.org").TrimEnd('/');
            var qrImageUrl = $"https://api.qrserver.com/v1/create-qr-code/?size=200x200&data={Uri.EscapeDataString($"RUFEST-PASS:{order.OrderReference}")}";

            await _emailService.SendEmailAsync(
                to: order.BuyerEmail,
                subject: $"Your RUFEST Ticket Pass — {order.OrderReference}",
                htmlBody: $@"
                <div style='font-family: Arial, sans-serif; max-width: 540px; margin: auto; background: #120d0a; color: #fff; padding: 24px; border-radius: 12px;'>
                    <h2 style='color: #ffa62b; margin-top: 0;'>Rukpokwu Festival (RUFEST) E-Ticket</h2>
                    <p>Hello <strong>{dto.Buyer.FullName}</strong>,</p>
                    <p>Your payment of <strong>{order.Currency}{order.Total:N0}</strong> is confirmed! Present this QR code at the festival gate:</p>
                    <div style='text-align: center; background: #fff; padding: 16px; border-radius: 10px; margin: 20px 0;'>
                        <img src='{qrImageUrl}' alt='Ticket QR Code' style='width: 200px; height: 200px;' />
                        <p style='color: #111; font-weight: bold; margin: 8px 0 0;'>{order.OrderReference}</p>
                    </div>
                    <ul style='line-height: 1.7; padding-left: 18px;'>
                        <li><strong>Pass Tier:</strong> {order.Tier.ToUpperInvariant()} (x{order.Quantity})</li>
                        <li><strong>Date:</strong> December 30, 2026 – January 1, 2027</li>
                        <li><strong>Venue:</strong> State Primary School Field, Rukpokwu</li>
                    </ul>
                    <p><a href='{frontendUrl}/tickets' style='color: #ffa62b;'>View My Tickets Online</a></p>
                </div>"
            );
        }
        catch
        {
            // Never fail order confirmation if SendGrid is temporarily unreachable
        }

        return new TicketOrderResponse(true, "Payment verified! Your e-ticket has been emailed.", dto);
    }

    public async Task<TicketOrderResponse> ResendOrderEmailAsync(string orderReference)
    {
        var order = await _dbContext.LoadAsync<TicketOrderEntity>(orderReference);
        if (order is null)
            return new TicketOrderResponse(false, "Ticket order not found.");

        if (!string.Equals(order.Status, "confirmed", StringComparison.OrdinalIgnoreCase))
            return new TicketOrderResponse(false, "Only confirmed ticket orders can have their e-ticket resent.");

        var dto = TicketMapper.ToOrderDto(order);
        var frontendUrl = (_config["Frontend:BaseUrl"] ?? "https://rufest.org").TrimEnd('/');
        var qrImageUrl = $"https://api.qrserver.com/v1/create-qr-code/?size=200x200&data={Uri.EscapeDataString($"RUFEST-PASS:{order.OrderReference}")}";

        await _emailService.SendEmailAsync(
            to: order.BuyerEmail,
            subject: $"Your RUFEST Ticket Pass — {order.OrderReference}",
            htmlBody: $@"
            <div style='font-family: Arial, sans-serif; max-width: 540px; margin: auto; background: #120d0a; color: #fff; padding: 24px; border-radius: 12px;'>
                <h2 style='color: #ffa62b; margin-top: 0;'>Rukpokwu Festival (RUFEST) E-Ticket</h2>
                <p>Hello <strong>{dto.Buyer.FullName}</strong>,</p>
                <p>Your payment of <strong>{order.Currency}{order.Total:N0}</strong> is confirmed! Present this QR code at the festival gate:</p>
                <div style='text-align: center; background: #fff; padding: 16px; border-radius: 10px; margin: 20px 0;'>
                    <img src='{qrImageUrl}' alt='Ticket QR Code' style='width: 200px; height: 200px;' />
                    <p style='color: #111; font-weight: bold; margin: 8px 0 0;'>{order.OrderReference}</p>
                </div>
                <ul style='line-height: 1.7; padding-left: 18px;'>
                    <li><strong>Pass Tier:</strong> {order.Tier.ToUpperInvariant()} (x{order.Quantity})</li>
                    <li><strong>Date:</strong> {order.EventDate}</li>
                    <li><strong>Venue:</strong> {order.Venue}</li>
                </ul>
                <p><a href='{frontendUrl}/tickets/success?ref={order.OrderReference}' style='color: #ffa62b;'>View My Ticket Online</a></p>
            </div>"
        );

        return new TicketOrderResponse(true, $"E-ticket resent to {order.BuyerEmail}!", dto);
    }


}
