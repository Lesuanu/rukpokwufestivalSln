using Microsoft.AspNetCore.Mvc;

namespace rukpokwufestivalapi.Features.Vendors.VendorsOrder;

public static class VendorOrderEndpoints
{
    public static void MapVendorOrderEndpoints(this IEndpointRouteBuilder app)
    {
        // Buyer places order with live GPS coordinates
        app.MapPost("/api/vendor-orders", async (
            [FromBody] PlaceVendorOrderRequest request,
            [FromServices] VendorOrderHandlers handlers) =>
        {
            var (status, body) = await handlers.PlaceOrderAsync(request);
            return Results.Json(body, statusCode: status);
        })
        .AllowAnonymous();

        // Buyer live GPS heartbeat while waiting
        app.MapPatch("/api/vendor-orders/{orderId}/location", async (
            [FromRoute] string orderId,
            [FromBody] UpdateBuyerLocationRequest request,
            [FromServices] VendorOrderHandlers handlers) =>
        {
            var ok = await handlers.UpdateBuyerLocationAsync(orderId, request);
            return ok ? Results.Ok(new { updated = true }) : Results.BadRequest(new { updated = false });
        })
        .AllowAnonymous();

        // Vendor views active deliveries with live buyer coordinates
        app.MapGet("/api/vendors/{vendorId}/orders/active", async (
            [FromRoute] string vendorId,
            [FromServices] VendorOrderHandlers handlers) =>
            Results.Ok(await handlers.GetActiveOrdersForVendorAsync(vendorId)))
            .RequireAuthorization();

        // Vendor confirms payment on arrival -> deletes buyer location
        app.MapPost("/api/vendor-orders/{orderId}/complete-and-purge", async (
            [FromRoute] string orderId,
            [FromServices] VendorOrderHandlers handlers) =>
        {
            var (success, message, order) = await handlers.CompleteDeliveryAndDeleteLocationAsync(orderId);
            return success ? Results.Ok(new { success, message, order }) : Results.NotFound(new { success, message });
        })
        .RequireAuthorization();
    }
}

