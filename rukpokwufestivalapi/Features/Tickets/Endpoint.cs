using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using rukpokwufestivalapi.Features.Tickets;


namespace API.Endpoints;

public static class TicketEndpoints
{
    public static void MapTicketEndpoints(this IEndpointRouteBuilder app)
    {
        var publicGroup = app.MapGroup("/api/tickets");

        // =========================================================
        // PUBLIC BUYER ENDPOINTS (MATCHING TicketService)
        // =========================================================

        publicGroup.MapGet("/tiers", async ([FromServices] TicketTierHandlers handlers) =>
            Results.Ok(await handlers.GetAllAsync(includeUnavailable: false)))
            .AllowAnonymous();

        publicGroup.MapPost("/orders", async (
            [FromBody] CreateTicketOrderRequest request,
            [FromServices] IValidator<CreateTicketOrderRequest> validator,
            [FromServices] TicketOrderHandlers handlers) =>
        {
            var validation = await validator.ValidateAsync(request);
            if (!validation.IsValid)
                return Results.ValidationProblem(validation.ToDictionary());

            var (statusCode, body) = await handlers.CreateOrderAsync(request);
            return Results.Json(body, statusCode: statusCode);
        })
        .AllowAnonymous();

        publicGroup.MapGet("/orders/{orderReference}", async (
            [FromRoute] string orderReference,
            [FromServices] TicketOrderHandlers handlers) =>
        {
            var order = await handlers.GetByReferenceAsync(orderReference);
            return order is null ? Results.NotFound(new { message = "Order not found." }) : Results.Ok(order);
        })
        .AllowAnonymous();

        publicGroup.MapGet("/orders", async (
            [FromQuery] string email,
            [FromServices] TicketOrderHandlers handlers) =>
        {
            if (string.IsNullOrWhiteSpace(email))
                return Results.BadRequest(new { message = "Email query parameter is required." });

            return Results.Ok(await handlers.GetByEmailAsync(email));
        })
        .AllowAnonymous();

        publicGroup.MapPost("/orders/{orderReference}/cancel", async (
            [FromRoute] string orderReference,
            [FromServices] TicketOrderHandlers handlers) =>
        {
            var result = await handlers.CancelOrderAsync(orderReference);
            return result.Success ? Results.Ok(result) : Results.BadRequest(result);
        })
        .AllowAnonymous();

        // =========================================================
        // ORGANIZER CRUD & ORDER MANAGEMENT
        // =========================================================

        var organizerGroup = app.MapGroup("/api/organizer/tickets")
            .RequireAuthorization(policy => policy.RequireRole("Organizer", "ORGANIZER"));

        // Tiers CRUD
        organizerGroup.MapGet("/tiers", async ([FromServices] TicketTierHandlers handlers) =>
            Results.Ok(await handlers.GetAllAsync(includeUnavailable: true)));

        organizerGroup.MapPost("/tiers", async (
            [FromBody] UpsertTicketTierRequest request,
            [FromServices] IValidator<UpsertTicketTierRequest> validator,
            [FromServices] TicketTierHandlers handlers) =>
        {
            var validation = await validator.ValidateAsync(request);
            if (!validation.IsValid)
                return Results.ValidationProblem(validation.ToDictionary());

            var result = await handlers.CreateAsync(request);
            return Results.Created($"/api/tickets/tiers/{result.Tier!.Id}", result);
        });

        organizerGroup.MapPut("/tiers/{id}", async (
            [FromRoute] string id,
            [FromBody] UpsertTicketTierRequest request,
            [FromServices] IValidator<UpsertTicketTierRequest> validator,
            [FromServices] TicketTierHandlers handlers) =>
        {
            var validation = await validator.ValidateAsync(request);
            if (!validation.IsValid)
                return Results.ValidationProblem(validation.ToDictionary());

            var result = await handlers.UpdateAsync(id, request);
            return result is null ? Results.NotFound(new { message = "Tier not found." }) : Results.Ok(result);
        });

        organizerGroup.MapDelete("/tiers/{id}", async (
            [FromRoute] string id,
            [FromServices] TicketTierHandlers handlers) =>
        {
            var result = await handlers.DeleteAsync(id);
            return result is null ? Results.NotFound(new { message = "Tier not found." }) : Results.Ok(result);
        });

        organizerGroup.MapPost("/tiers/seed", async ([FromServices] TicketTierHandlers handlers) =>
            Results.Ok(await handlers.SeedDefaultsAsync()));

        // Orders Management (Confirm / Check-In Gate Scan / Refund)
        organizerGroup.MapGet("/orders", async ([FromServices] TicketOrderHandlers handlers) =>
            Results.Ok(await handlers.GetAllOrdersAsync()));

        organizerGroup.MapMethods("/orders/{orderReference}/status", new[] { "PATCH", "PUT" }, async (
            [FromRoute] string orderReference,
            [FromBody] UpdateTicketOrderStatusRequest request,
            [FromServices] TicketOrderHandlers handlers) =>
        {
            var result = await handlers.UpdateStatusAsync(orderReference, request.Status);
            if (result is null)
                return Results.NotFound(new { message = "Order not found." });

            return result.Success ? Results.Ok(result) : Results.BadRequest(result);
        });

        publicGroup.MapPost("/orders/{orderReference}/verify", async (
            [FromRoute] string orderReference,
            [FromServices] TicketOrderHandlers handlers) =>
                {
                    var result = await handlers.VerifyOrderPaymentAsync(orderReference);
                    return result.Success ? Results.Ok(result) : Results.BadRequest(result);
                })
        .AllowAnonymous();

        organizerGroup.MapPost("/orders/{orderReference}/resend-email", async (
            [FromRoute] string orderReference,
            [FromServices] TicketOrderHandlers handlers) =>
        {
            var result = await handlers.ResendOrderEmailAsync(orderReference);
            return result.Success ? Results.Ok(result) : Results.BadRequest(result);
        });
    }
}
