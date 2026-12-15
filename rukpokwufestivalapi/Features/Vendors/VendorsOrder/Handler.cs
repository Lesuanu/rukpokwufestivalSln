using Amazon.DynamoDBv2.DataModel;
using rukpokwufestivalapi.Domain.Entities;

namespace rukpokwufestivalapi.Features.Vendors.VendorsOrder;

public class VendorOrderHandlers
{
    private readonly IDynamoDBContext _dbContext;

    public VendorOrderHandlers(IDynamoDBContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<(int StatusCode, object Body)> PlaceOrderAsync(PlaceVendorOrderRequest req)
    {
        var vendor = await _dbContext.LoadAsync<VendorApplication>(req.VendorId);
        if (vendor is null || !string.Equals(vendor.Status, "Approved", StringComparison.OrdinalIgnoreCase))
            return (404, new { success = false, message = "Approved vendor not found." });

        var order = new VendorOrder
        {
            Id = $"ORD-{DateTime.UtcNow:HHmmss}-{Random.Shared.Next(100, 999)}",
            VendorId = vendor.Id,
            VendorName = vendor.BusinessName,
            BoothNumber = string.IsNullOrWhiteSpace(vendor.BoothNumber) ? "Main Field" : vendor.BoothNumber,
            BoothLatitude = vendor.BoothLatitude ?? 4.8856,
            BoothLongitude = vendor.BoothLongitude ?? 7.0014,
            BuyerName = req.BuyerName.Trim(),
            BuyerPhone = req.BuyerPhone.Trim(),
            LandmarkNote = req.LandmarkNote?.Trim(),
            BuyerLatitude = req.BuyerLatitude,
            BuyerLongitude = req.BuyerLongitude,
            IsLocationDeleted = false,
            ItemSummary = req.ItemSummary.Trim(),
            TotalAmount = req.TotalAmount,
            PaymentMethod = req.PaymentMethod,
            Status = "PendingDelivery",
            CreatedAt = DateTime.UtcNow
        };

        await _dbContext.SaveAsync(order);
        return (201, new { success = true, message = "Order sent to vendor! Keep GPS open until delivery.", order });
    }

    public async Task<List<VendorOrder>> GetActiveOrdersForVendorAsync(string vendorId)
    {
        var all = await _dbContext.ScanAsync<VendorOrder>(new List<ScanCondition>()).GetRemainingAsync();
        return all
            .Where(o => o.VendorId == vendorId && o.Status == "PendingDelivery")
            .OrderByDescending(o => o.CreatedAt)
            .ToList();
    }

    // Optional live ping as buyer walks around the field
    public async Task<bool> UpdateBuyerLocationAsync(string orderId, UpdateBuyerLocationRequest req)
    {
        var order = await _dbContext.LoadAsync<VendorOrder>(orderId);
        if (order is null || order.Status != "PendingDelivery" || order.IsLocationDeleted)
            return false;

        order.BuyerLatitude = req.BuyerLatitude;
        order.BuyerLongitude = req.BuyerLongitude;
        if (!string.IsNullOrWhiteSpace(req.LandmarkNote))
            order.LandmarkNote = req.LandmarkNote.Trim();

        await _dbContext.SaveAsync(order);
        return true;
    }

    // Seller locates buyer, collects payment, and permanently deletes buyer's GPS location
    public async Task<(bool Success, string Message, VendorOrder? Order)> CompleteDeliveryAndDeleteLocationAsync(string orderId)
    {
        var order = await _dbContext.LoadAsync<VendorOrder>(orderId);
        if (order is null)
            return (false, "Order not found.", null);

        order.Status = "DeliveredAndPaid";
        order.CompletedAt = DateTime.UtcNow;

        // Permanently wipe buyer's coordinates from DynamoDB
        order.BuyerLatitude = null;
        order.BuyerLongitude = null;
        order.LandmarkNote = null;
        order.IsLocationDeleted = true;

        await _dbContext.SaveAsync(order);
        return (true, "Payment confirmed and buyer location permanently deleted.", order);
    }
}
