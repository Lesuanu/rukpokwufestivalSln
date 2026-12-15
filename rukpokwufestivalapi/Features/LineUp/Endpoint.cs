namespace rukpokwufestivalapi.Features.LineUp;

using FluentValidation;
using Microsoft.AspNetCore.Mvc;


public static class LineupEndpoints
{
    public static void MapLineupEndpoints(this IEndpointRouteBuilder app)
    {
        // Public endpoints (Apply + Public Lineup/Vendors Directory)
        app.MapPost("/api/lineup/apply", async (
            [FromBody] SubmitLineupApplicationRequest request,
            [FromServices] IValidator<SubmitLineupApplicationRequest> validator,
            [FromServices] LineupHandlers handlers) =>
        {
            var validation = await validator.ValidateAsync(request);
            if (!validation.IsValid)
                return Results.ValidationProblem(validation.ToDictionary());

            var res = await handlers.SubmitAsync(request);
            return Results.Created($"/api/lineup/{res.Item!.Id}", res);
        })
        .AllowAnonymous();

        app.MapGet("/api/lineup", async (
            [FromQuery] string? roleType,
            [FromServices] LineupHandlers handlers) =>
            Results.Ok(await handlers.GetPublicApprovedAsync(roleType)))
            .AllowAnonymous();

        // Organizer Approval & Booth/Slot Assignment
        var orgGroup = app.MapGroup("/api/organizer/lineup")
            .RequireAuthorization(policy => policy.RequireRole("Organizer", "ORGANIZER"));

        orgGroup.MapGet("/", async ([FromServices] LineupHandlers handlers) =>
            Results.Ok(await handlers.GetAllForOrganizerAsync()));

        orgGroup.MapMethods("/{id}/review", new[] { "PATCH", "PUT" }, async (
            [FromRoute] string id,
            [FromBody] ReviewLineupApplicationRequest request,
            [FromServices] LineupHandlers handlers) =>
        {
            var res = await handlers.ReviewAsync(id, request);
            return res is null ? Results.NotFound(new { message = "Application not found." }) : Results.Ok(res);
        });

        orgGroup.MapDelete("/{id}", async (
            [FromRoute] string id,
            [FromServices] LineupHandlers handlers) =>
        {
            var res = await handlers.DeleteAsync(id);
            return res is null ? Results.NotFound(new { message = "Application not found." }) : Results.Ok(res);
        });
    }
}
