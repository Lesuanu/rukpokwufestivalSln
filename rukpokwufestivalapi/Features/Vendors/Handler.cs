using Amazon.DynamoDBv2.DataModel;
using Amazon.Runtime;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using rukpokwufestivalapi.Domain.Entities;
using rukpokwufestivalapi.Features.Services;
using System.Net.Http.Headers;
using System.Text.Json;

namespace rukpokwufestivalapi.Features.Vendors;

public class VendorHandlers
{
    private readonly IDynamoDBContext _dbContext;
    private readonly IEmailService _emailService;
    private readonly IConfiguration _config;
    private readonly IHttpClientFactory _httpClientFactory;

    public VendorHandlers(IDynamoDBContext dbContext, IEmailService emailService, IConfiguration config, IHttpClientFactory httpClientFactory)
    {
        _dbContext = dbContext;
        _emailService = emailService;
        _config = config;
        _httpClientFactory = httpClientFactory;
    }

    private static VendorResponse ToResponse(VendorApplication v) => new(
        v.Id, v.UserId, v.ContactName, v.Email, v.Phone,
        v.BusinessName, v.Category, v.Website, v.Description,
        v.LogoOrBannerUrl, v.BoothNumber ?? string.Empty,
        v.Status, v.PaymentStatus ?? "Unpaid",
        v.RejectionReason, v.IsFeatured, v.CreatedAt
    );

    public async Task<(int StatusCode, VendorActionResponse Body)> SubmitAsync(
    SubmitVendorApplicationRequest req,
    string? userId,
    string? userName,
    string? userEmail)
    {
        var normalizedEmail = (!string.IsNullOrWhiteSpace(req.Email) ? req.Email : (userEmail ?? string.Empty))
            .Trim()
            .ToLowerInvariant();
        var normalizedBusiness = req.BusinessName.Trim();

        var existingAll = await _dbContext.ScanAsync<VendorApplication>(new List<ScanCondition>()).GetRemainingAsync();
        var duplicate = existingAll.FirstOrDefault(v =>
            !string.Equals(v.Status, "Rejected", StringComparison.OrdinalIgnoreCase) &&
            (
                (!string.IsNullOrWhiteSpace(userId) && v.UserId == userId) ||
                (!string.IsNullOrWhiteSpace(normalizedEmail) && string.Equals(v.Email, normalizedEmail, StringComparison.OrdinalIgnoreCase)) ||
                string.Equals(v.BusinessName.Trim(), normalizedBusiness, StringComparison.OrdinalIgnoreCase)
            ));

        if (duplicate is not null)
        {
            return (409, new VendorActionResponse(
                false,
                $"An application for '{duplicate.BusinessName}' already exists (Status: {duplicate.Status}). Check your Vendor Details page to view or edit it.",
                ToResponse(duplicate)
            ));
        }

        var entity = new VendorApplication
        {
            Id = Guid.NewGuid().ToString(),
            UserId = userId ?? string.Empty,
            ContactName = !string.IsNullOrWhiteSpace(req.ContactName) ? req.ContactName.Trim() : (userName ?? "Vendor"),
            Email = normalizedEmail,
            Phone = req.Phone?.Trim() ?? string.Empty,
            BusinessName = normalizedBusiness,
            Category = req.Category.Trim(),
            Website = req.Website?.Trim(),
            Description = req.Description.Trim(),
            LogoOrBannerUrl = req.LogoOrBannerUrl?.Trim(),
            BoothNumber = string.Empty,
            Status = "Pending",
            PaymentStatus = "Unpaid",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        await _dbContext.SaveAsync(entity);

        if (!string.IsNullOrWhiteSpace(entity.Email))
        {
            try
            {
                await _emailService.SendEmailAsync(
                    to: entity.Email,
                    subject: $"RUFEST Vendor Application Received — {entity.BusinessName}",
                    htmlBody: $"<p>Hello <strong>{entity.ContactName}</strong>,</p><p>We received your stall application for <strong>{entity.BusinessName}</strong> ({entity.Category}). Our Vendor Coordinator will review it and send your stall assignment shortly.</p>"
                );
            }
            catch { }
        }

        return (201, new VendorActionResponse(true, "Vendor application submitted!", ToResponse(entity)));
    }


    public async Task<List<VendorResponse>> GetApprovedAsync()
    {
        var all = await _dbContext.ScanAsync<VendorApplication>(new List<ScanCondition>()).GetRemainingAsync();
        return all
            .Where(v => string.Equals(v.Status, "Approved", StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(v => v.IsFeatured)
            .ThenBy(v => v.BusinessName)
            .Select(ToResponse)
            .ToList();
    }

    public async Task<VendorResponse?> GetByIdAsync(string id)
    {
        var v = await _dbContext.LoadAsync<VendorApplication>(id);
        return v is null ? null : ToResponse(v);
    }

    public async Task<List<VendorResponse>> GetAllForOrganizerAsync()
    {
        var all = await _dbContext.ScanAsync<VendorApplication>(new List<ScanCondition>()).GetRemainingAsync();
        return all.OrderByDescending(v => v.CreatedAt).Select(ToResponse).ToList();
    }

    public async Task<VendorActionResponse?> UpdateAsync(string id, UpdateVendorRequest req)
    {
        var v = await _dbContext.LoadAsync<VendorApplication>(id);
        if (v is null) return null;

        v.BusinessName = req.BusinessName.Trim();
        v.Category = req.Category.Trim();
        v.Website = req.Website?.Trim();
        v.Description = req.Description.Trim();
        if (!string.IsNullOrWhiteSpace(req.Phone)) v.Phone = req.Phone.Trim();
        if (req.LogoOrBannerUrl is not null) v.LogoOrBannerUrl = req.LogoOrBannerUrl.Trim();
        v.UpdatedAt = DateTime.UtcNow;

        await _dbContext.SaveAsync(v);
        return new VendorActionResponse(true, $"Updated '{v.BusinessName}'.", ToResponse(v));
    }

    public async Task<VendorActionResponse?> DeleteAsync(string id)
    {
        var v = await _dbContext.LoadAsync<VendorApplication>(id);
        if (v is null) return null;

        await _dbContext.DeleteAsync(v);
        return new VendorActionResponse(true, $"Deleted '{v.BusinessName}'.");
    }

    public async Task<VendorResponse?> GetMyVendorAsync(string? userId, string? email)
    {
        var all = await _dbContext.ScanAsync<VendorApplication>(new List<ScanCondition>()).GetRemainingAsync();
        var match = all.FirstOrDefault(v =>
            (!string.IsNullOrWhiteSpace(userId) && v.UserId == userId) ||
            (!string.IsNullOrWhiteSpace(email) && string.Equals(v.Email, email, StringComparison.OrdinalIgnoreCase)));

        return match is null ? null : ToResponse(match);
    }

    public async Task<VendorActionResponse?> ReviewAsync(string id, ReviewVendorRequest req)
    {
        var v = await _dbContext.LoadAsync<VendorApplication>(id);
        if (v is null) return null;

        var statusChanged = !string.Equals(v.Status, req.Status.Trim(), StringComparison.OrdinalIgnoreCase);
        v.Status = req.Status.Trim();

        var allVendors = await _dbContext.ScanAsync<VendorApplication>(new List<ScanCondition>()).GetRemainingAsync();
        var usedBooths = allVendors
            .Where(x => x.Id != v.Id)
            .Select(x => (x.BoothNumber ?? string.Empty).Trim().ToUpperInvariant())
            .Where(b => !string.IsNullOrEmpty(b))
            .ToHashSet();

        if (!string.IsNullOrWhiteSpace(req.BoothNumber))
        {
            var desiredBooth = req.BoothNumber.Trim().ToUpperInvariant();
            if (usedBooths.Contains(desiredBooth))
                return new VendorActionResponse(false, $"Booth '{desiredBooth}' is already assigned to another vendor.");

            v.BoothNumber = desiredBooth;
        }
        else if (string.Equals(v.Status, "Approved", StringComparison.OrdinalIgnoreCase) &&
                 string.IsNullOrWhiteSpace(v.BoothNumber))
        {
            int num = 1;
            string candidate;
            do
            {
                candidate = $"A-{num:D2}";
                num++;
            } while (usedBooths.Contains(candidate));

            v.BoothNumber = candidate;
        }

        if (!string.IsNullOrWhiteSpace(req.PaymentStatus))
            v.PaymentStatus = req.PaymentStatus.Trim();
        if (req.Price.HasValue && req.Price.Value >= 0)
            v.Price = req.Price.Value;
        if (!string.IsNullOrWhiteSpace(req.StallSize))
            v.StallSize = req.StallSize.Trim();
        if (req.RejectionReason is not null)
            v.RejectionReason = req.RejectionReason.Trim();
        if (req.IsFeatured.HasValue)
            v.IsFeatured = req.IsFeatured.Value;

        v.UpdatedAt = DateTime.UtcNow;
        await _dbContext.SaveAsync(v);

        if (statusChanged && !string.IsNullOrWhiteSpace(v.Email) &&
            (string.Equals(v.Status, "Approved", StringComparison.OrdinalIgnoreCase) ||
             string.Equals(v.Status, "Rejected", StringComparison.OrdinalIgnoreCase)))
        {
            var isApproved = string.Equals(v.Status, "Approved", StringComparison.OrdinalIgnoreCase);
            var frontendUrl = (_config["Frontend:BaseUrl"] ?? "https://rufest.org").TrimEnd('/');
            var payLink = $"{frontendUrl}/vendor/details";
            var boothInfo = !string.IsNullOrWhiteSpace(v.BoothNumber)
                ? $"<p><strong>Assigned Stall / Booth:</strong> {v.BoothNumber} ({v.StallSize})</p>"
                : "";
            var noteInfo = !isApproved && !string.IsNullOrWhiteSpace(v.RejectionReason)
                ? $"<p><strong>Reason:</strong> {v.RejectionReason}</p>"
                : "";

            try
            {
                await _emailService.SendEmailAsync(
                    to: v.Email,
                    subject: $"RUFEST Vendor Application {v.Status} — {v.BusinessName}",
                    htmlBody: isApproved
                        ? $"<p>Congratulations <strong>{v.BusinessName}</strong>!</p><p>Your vendor stall application for RUFEST has been <strong>APPROVED</strong>.</p>{boothInfo}<p><strong>Stall Fee:</strong> ₦{v.Price:N0}</p><p><a href='{payLink}' style='display:inline-block;background:#f97316;color:#fff;padding:10px 18px;border-radius:8px;text-decoration:none;font-weight:bold;'>Complete Stall Payment</a></p>"
                        : $"<p>Hello <strong>{v.ContactName}</strong>,</p><p>Thank you for applying for a vendor stall at RUFEST. Unfortunately, we could not approve <strong>{v.BusinessName}</strong> at this time.</p>{noteInfo}"
                );
            }
            catch { }
        }

        return new VendorActionResponse(true, $"{v.BusinessName} updated (Booth: {v.BoothNumber}, Fee: ₦{v.Price:N0}).", ToResponse(v));
    }


    public async Task<(int StatusCode, object Body)> InitializeStallPaymentAsync(string vendorId)
    {
        var v = await _dbContext.LoadAsync<VendorApplication>(vendorId);
        if (v is null)
            return (404, new { success = false, message = "Vendor application not found." });

        if (!string.Equals(v.Status, "Approved", StringComparison.OrdinalIgnoreCase))
            return (400, new { success = false, message = "Your vendor application must be approved before paying the stall fee." });

        if (string.Equals(v.PaymentStatus, "Paid", StringComparison.OrdinalIgnoreCase))
            return (400, new { success = false, message = "This vendor stall fee is already paid." });

        if (v.Price <= 0)
        {
            v.PaymentStatus = "Paid";
            v.UpdatedAt = DateTime.UtcNow;
            await _dbContext.SaveAsync(v);
            return (200, new { success = true, message = "Complimentary stall confirmed!", vendor = ToResponse(v) });
        }

        var secretKey = _config["Paystack:SecretKey"];
        if (string.IsNullOrWhiteSpace(secretKey))
            return (500, new { success = false, message = "Paystack secret key is not configured." });

        var frontendUrl = (_config["Frontend:BaseUrl"] ?? "https://rufest.org").TrimEnd('/');
        var reference = $"RUF-VND-{v.Id}_{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}";
        var buyerEmail = !string.IsNullOrWhiteSpace(v.Email) ? v.Email : "vendors@rufest.org";

        var client = _httpClientFactory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", secretKey);

        var payload = new
        {
            email = buyerEmail,
            amount = (long)(v.Price * 100), // Naira to Kobo
            currency = "NGN",
            reference,
            callback_url = $"{frontendUrl}/vendor/details?reference={reference}",
            channels = new[] { "bank_transfer", "bank", "ussd", "qr", "card" },
            metadata = new
            {
                type = "vendor_stall_fee",
                vendorId = v.Id,
                businessName = v.BusinessName,
                boothNumber = v.BoothNumber
            }
        };

        var res = await client.PostAsJsonAsync("https://api.paystack.co/transaction/initialize", payload);
        var rawJson = await res.Content.ReadAsStringAsync();

        if (!res.IsSuccessStatusCode)
            return (502, new { success = false, message = "Paystack initialization failed.", details = rawJson });

        using var doc = JsonDocument.Parse(rawJson);
        var authUrl = doc.RootElement.GetProperty("data").GetProperty("authorization_url").GetString();

        return (200, new
        {
            success = true,
            reference,
            authorizationUrl = authUrl
        });
    }

    public async Task<VendorActionResponse> VerifyStallPaymentAsync(string reference)
    {
        // Extract vendorId from "RUF-VND-{vendorId}_{timestamp}"
        var withoutPrefix = reference.StartsWith("RUF-VND-", StringComparison.OrdinalIgnoreCase)
            ? reference.Substring("RUF-VND-".Length)
            : reference;
        var vendorId = withoutPrefix.Split('_')[0];

        var v = await _dbContext.LoadAsync<VendorApplication>(vendorId);
        if (v is null)
            return new VendorActionResponse(false, "Vendor record not found for this payment reference.");

        // Idempotent: return immediately if already marked Paid
        if (string.Equals(v.PaymentStatus, "Paid", StringComparison.OrdinalIgnoreCase))
            return new VendorActionResponse(true, "Vendor stall payment is already confirmed!", ToResponse(v));

        var secretKey = _config["Paystack:SecretKey"];
        if (string.IsNullOrWhiteSpace(secretKey))
            return new VendorActionResponse(false, "Paystack secret key is not configured.");

        var client = _httpClientFactory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", secretKey);

        var verifyRes = await client.GetAsync(
            $"https://api.paystack.co/transaction/verify/{Uri.EscapeDataString(reference)}");

        if (!verifyRes.IsSuccessStatusCode)
            return new VendorActionResponse(false, "Could not verify payment with Paystack.");

        using var doc = JsonDocument.Parse(await verifyRes.Content.ReadAsStringAsync());
        var data = doc.RootElement.GetProperty("data");
        var status = data.GetProperty("status").GetString();
        var amountKobo = data.GetProperty("amount").GetInt64();
        var expectedKobo = (long)(v.Price * 100);

        if (!string.Equals(status, "success", StringComparison.OrdinalIgnoreCase) || amountKobo < expectedKobo)
            return new VendorActionResponse(false, "Payment is not completed or amount mismatch.");

        v.PaymentStatus = "Paid";
        v.UpdatedAt = DateTime.UtcNow;
        await _dbContext.SaveAsync(v);

        if (!string.IsNullOrWhiteSpace(v.Email))
        {
            try
            {
                await _emailService.SendEmailAsync(
                    to: v.Email,
                    subject: $"RUFEST Vendor Stall Receipt — {v.BusinessName} ({v.BoothNumber})",
                    htmlBody: $@"
                        <div style='font-family: Arial, sans-serif; max-width: 540px; margin: auto; background: #120d0a; color: #fff; padding: 24px; border-radius: 12px;'>
                            <h2 style='color: #4ade80; margin-top: 0;'>Vendor Stall Payment Confirmed!</h2>
                            <p>Hello <strong>{v.ContactName}</strong>,</p>
                            <p>Your stall fee of <strong>₦{v.Price:N0}</strong> for <strong>{v.BusinessName}</strong> has been received.</p>
                            <ul style='line-height: 1.7; padding-left: 18px;'>
                                <li><strong>Assigned Booth:</strong> {v.BoothNumber} ({v.StallSize})</li>
                                <li><strong>Payment Reference:</strong> {reference}</li>
                                <li><strong>Setup Day:</strong> December 29, 2026 (2:00 PM – 8:00 PM)</li>
                                <li><strong>Festival Dates:</strong> December 30, 2026 – January 1, 2027</li>
                                <li><strong>Venue:</strong> State Primary School Field, Rukpokwu</li>
                            </ul>
                        </div>"
                );
            }
            catch { }
        }

        return new VendorActionResponse(true, "Stall fee paid! Your booth is now confirmed.", ToResponse(v));
    }

    public async Task<VendorActionResponse?> UpdateBoothLocationAsync(string id, double latitude, double longitude)
    {
        var v = await _dbContext.LoadAsync<VendorApplication>(id);
        if (v is null) return null;

        v.BoothLatitude = latitude;
        v.BoothLongitude = longitude;
        v.UpdatedAt = DateTime.UtcNow;

        await _dbContext.SaveAsync(v);
        return new VendorActionResponse(true, $"Booth {v.BoothNumber} GPS pinned!", ToResponse(v));
    }

}
