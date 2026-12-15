using System.Security.Claims;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;

namespace rukpokwufestivalapi.Features.Vendors;

public static class VendorEndpoints
{
    public static void MapVendorEndpoints(this IEndpointRouteBuilder app)
    {
        // Public / Applicant Endpoints (for vendor, vendor-list, vendor-details, vendor-edit)
        app.MapPost("/api/vendors/apply", async (
            [FromBody] SubmitVendorApplicationRequest request,
            [FromServices] IValidator<SubmitVendorApplicationRequest> validator,
            [FromServices] VendorHandlers handlers,
            ClaimsPrincipal user) =>
        {
            var validation = await validator.ValidateAsync(request);
            if (!validation.IsValid)
                return Results.ValidationProblem(validation.ToDictionary());

            var userId = user.FindFirstValue(ClaimTypes.NameIdentifier) ?? user.FindFirstValue("sub");
            var email = user.FindFirstValue(ClaimTypes.Email) ?? user.FindFirstValue("email");
            var name = user.FindFirstValue(ClaimTypes.Name) ?? user.FindFirstValue("name");

            var (statusCode, res) = await handlers.SubmitAsync(request, userId, name, email);
            return statusCode == 201
                        ? Results.Created($"/api/vendors/{res.Vendor!.Id}", res)
                        : Results.Json(res, statusCode: statusCode);
        })
        .AllowAnonymous();

        app.MapGet("/api/vendors", async ([FromServices] VendorHandlers handlers) =>
            Results.Ok(await handlers.GetApprovedAsync()))
            .AllowAnonymous();

        app.MapGet("/api/vendors/{id}", async (
            [FromRoute] string id,
            [FromServices] VendorHandlers handlers) =>
        {
            var v = await handlers.GetByIdAsync(id);
            return v is null ? Results.NotFound(new { message = "Vendor not found." }) : Results.Ok(v);
        })
        .AllowAnonymous();

        app.MapPut("/api/vendors/{id}", async (
            [FromRoute] string id,
            [FromBody] UpdateVendorRequest request,
            [FromServices] VendorHandlers handlers) =>
        {
            var res = await handlers.UpdateAsync(id, request);
            return res is null ? Results.NotFound(new { message = "Vendor not found." }) : Results.Ok(res);
        });

        // Organizer & Vendor Coordinator Endpoints
        var coordGroup = app.MapGroup("/api/organizer/vendors")
            .RequireAuthorization(policy => policy.RequireRole("Organizer", "ORGANIZER", "VendorCoordinator"));

        coordGroup.MapGet("/", async ([FromServices] VendorHandlers handlers) =>
            Results.Ok(await handlers.GetAllForOrganizerAsync()));

        coordGroup.MapMethods("/{id}/review", new[] { "PATCH", "PUT" }, async (
            [FromRoute] string id,
            [FromBody] ReviewVendorRequest request,
            [FromServices] VendorHandlers handlers) =>
        {
            var res = await handlers.ReviewAsync(id, request);
            return res is null ? Results.NotFound(new { message = "Vendor not found." }) : Results.Ok(res);
        });

        coordGroup.MapDelete("/{id}", async (
            [FromRoute] string id,
            [FromServices] VendorHandlers handlers) =>
        {
            var res = await handlers.DeleteAsync(id);
            return res is null ? Results.NotFound(new { message = "Vendor not found." }) : Results.Ok(res);
        });

        app.MapGet("/api/vendors/me", async (
            [FromServices] VendorHandlers handlers,
            ClaimsPrincipal user) =>
                {
                    var userId = user.FindFirstValue(ClaimTypes.NameIdentifier) ?? user.FindFirstValue("sub");
                    var email = user.FindFirstValue(ClaimTypes.Email) ?? user.FindFirstValue("email");
                    var vendor = await handlers.GetMyVendorAsync(userId, email);
                    return vendor is null ? Results.NotFound(new { message = "No vendor application found." }) : Results.Ok(vendor);
                })
        .RequireAuthorization();

        app.MapPost("/api/vendors/{id}/pay", async (
            [FromRoute] string id,
            [FromServices] VendorHandlers handlers) =>
                {
                    var (statusCode, body) = await handlers.InitializeStallPaymentAsync(id);
                    return Results.Json(body, statusCode: statusCode);
                })
        .RequireAuthorization();

        app.MapPost("/api/vendors/verify-payment/{reference}", async (
            [FromRoute] string reference,
            [FromServices] VendorHandlers handlers) =>
        {
            var res = await handlers.VerifyStallPaymentAsync(reference);
            return res.Success ? Results.Ok(res) : Results.BadRequest(res);
        })
        .AllowAnonymous();

        app.MapPatch("/api/vendors/{id}/booth-location", async (
            [FromRoute] string id,
            [FromBody] PinBoothLocationRequest request,
            [FromServices] VendorHandlers handlers) =>
                {
                    var res = await handlers.UpdateBoothLocationAsync(id, request.Latitude, request.Longitude);
                    return res is null ? Results.NotFound(new { message = "Vendor not found." }) : Results.Ok(res);
                })
        .RequireAuthorization();

    }
    public record PinBoothLocationRequest(double Latitude, double Longitude);
}

