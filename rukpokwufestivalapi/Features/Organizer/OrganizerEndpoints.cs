using Application.Organizer.Handlers;
using Application.Organizer.Requests;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;

namespace API.Endpoints;

public static class OrganizerEndpoints
{
    public static void MapOrganizerEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/organizer")
            .RequireAuthorization(policy => policy.RequireRole("Organizer", "ORGANIZER"));

        // 1. GET /api/organizer/overview
        group.MapGet("/overview", async (
            [FromServices] GetOrganizerOverviewHandler handler) =>
        {
            var result = await handler.HandleAsync();
            return Results.Ok(result);
        })
        .WithName("GetOrganizerOverview");

        // 2. PATCH /api/organizer/applications/{id}/status
        group.MapPatch("/applications/{id}/status", async (
            [FromRoute] string id,
            [FromBody] UpdateApplicationStatusRequest request,
            [FromServices] IValidator<UpdateApplicationStatusRequest> validator,
            [FromServices] UpdateApplicationStatusHandler handler) =>
        {
            var validation = await validator.ValidateAsync(request);
            if (!validation.IsValid)
                return Results.ValidationProblem(validation.ToDictionary());

            var result = await handler.HandleAsync(id, request);
            return result is null
                ? Results.NotFound(new { message = "Application not found." })
                : Results.Ok(result);
        })
        .WithName("UpdateApplicationStatus");

        // 3. DELETE /api/organizer/applications/{id}
        group.MapDelete("/applications/{id}", async (
            [FromRoute] string id,
            [FromServices] DeleteApplicationHandler handler) =>
        {
            var result = await handler.HandleAsync(id);
            return result is null
                ? Results.NotFound(new { message = "Application not found." })
                : Results.Ok(result);
        })
        .WithName("DeletePageantApplication");

        // 4. POST /api/organizer/users/{id}/roles
        group.MapPost("/users/{id}/roles", async (
            [FromRoute] string id,
            [FromBody] ManageUserRolesRequest request,
            [FromServices] IValidator<ManageUserRolesRequest> validator,
            [FromServices] ManageUserRolesHandler handler) =>
        {
            var validation = await validator.ValidateAsync(request);
            if (!validation.IsValid)
                return Results.ValidationProblem(validation.ToDictionary());

            var result = await handler.HandleAsync(id, request);
            return result is null
                ? Results.NotFound(new { message = "User not found." })
                : Results.Ok(result);
        })
        .WithName("ManageUserRoles");
    }
}
