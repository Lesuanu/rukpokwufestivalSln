using Amazon.DynamoDBv2.DataModel;
using Application.Organizer.Requests;
using Domain.Entities;
using FluentValidation;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace rukpokwufestivalapi.Features.Organizer;

public static class OrganizerEndpoints
{
    public record CreateOrganizerAccessRequest(string Phone, string? Department, string Reason);
    public record ReviewOrganizerAccessRequest(string Status);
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
        group.MapMethods("/applications/{id}/status", ["PATCH", "PUT"], async (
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
        .WithName("DeletePageantApplication2");

        // 4. PUT /api/organizer/users/{id}/roles
        /*
        group.MapPut("/users/{id}/roles", async (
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
        .WithName("ManageUserRoles");*/
        group.MapPut("/users/{userId}/roles", async (
            string userId,
            [FromBody] ManageUserRolesRequest request,
            IValidator<ManageUserRolesRequest> validator, 
            [FromServices] ManageUserRolesHandler handler) =>
                {
                    // 1. Validate
                    var validationResult = await validator.ValidateAsync(request);
                    if (!validationResult.IsValid)
                    {
                        return Results.ValidationProblem(validationResult.ToDictionary());
                    }

                    // 2. Handle
                    var result = await handler.HandleAsync(userId, request);
                    if (result == null) return Results.NotFound();
                    return Results.Ok(result);
                });

        // 1. POST /api/organizer/request-access (Any logged-in user requests Organizer role)
        app.MapPost("/api/organizer/request-access", async (
            [FromBody] CreateOrganizerAccessRequest request,
            ClaimsPrincipal principal,
            [FromServices] IDynamoDBContext dbContext,
            [FromServices] UserManager<ApplicationUser> userManager) =>
        {
            if (string.IsNullOrWhiteSpace(request.Phone) || string.IsNullOrWhiteSpace(request.Reason))
                return Results.BadRequest(new { message = "Phone number and reason are required." });

            var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier)
                         ?? principal.FindFirstValue(JwtRegisteredClaimNames.Sub);

            var user = !string.IsNullOrWhiteSpace(userId) ? await userManager.FindByIdAsync(userId) : null;
            if (user is null) return Results.Unauthorized();

            if (user.Roles?.Any(r => r.Equals("Organizer", StringComparison.OrdinalIgnoreCase)) == true)
                return Results.BadRequest(new { message = "You already have Organizer access." });

            var existing = (await dbContext.ScanAsync<OrganizerRequest>(new List<ScanCondition>()).GetRemainingAsync())
                .FirstOrDefault(r => r.UserId == user.Id && r.Status == "Pending");

            if (existing is not null)
                return Results.Conflict(new { message = "Your Organizer access request is already pending review." });

            var item = new OrganizerRequest
            {
                Id = Guid.NewGuid().ToString(),
                UserId = user.Id,
                FullName = $"{user.FirstName} {user.LastName}".Trim(),
                Email = user.Email ?? string.Empty,
                Phone = request.Phone.Trim(),
                Department = string.IsNullOrWhiteSpace(request.Department) ? "General Committee" : request.Department.Trim(),
                Reason = request.Reason.Trim(),
                Status = "Pending",
                RequestedAt = DateTime.UtcNow
            };

            await dbContext.SaveAsync(item);
            return Results.Ok(new { message = "Organizer request submitted! A committee admin will review it shortly.", request = item });
        })
        .RequireAuthorization()
        .WithName("RequestOrganizerAccess");

        // 2. PATCH /api/organizer/requests/{id} (Existing Organizer approves or rejects)
        group.MapPatch("/requests/{id}", async (
            [FromRoute] string id,
            [FromBody] ReviewOrganizerAccessRequest request,
            [FromServices] IDynamoDBContext dbContext,
            [FromServices] UserManager<ApplicationUser> userManager) =>
        {
            var reqItem = await dbContext.LoadAsync<OrganizerRequest>(id);
            if (reqItem is null) return Results.NotFound(new { message = "Request not found." });

            if (string.Equals(request.Status, "Approved", StringComparison.OrdinalIgnoreCase))
            {
                reqItem.Status = "Approved";
                var targetUser = await userManager.FindByIdAsync(reqItem.UserId);
                if (targetUser is not null)
                {
                    targetUser.Roles ??= new List<string>();
                    if (!targetUser.Roles.Contains("Organizer", StringComparer.OrdinalIgnoreCase))
                    {
                        targetUser.Roles.Add("Organizer");
                        await userManager.UpdateAsync(targetUser);
                    }
                }
            }
            else if (string.Equals(request.Status, "Rejected", StringComparison.OrdinalIgnoreCase))
            {
                reqItem.Status = "Rejected";
            }
            else
            {
                return Results.BadRequest(new { message = "Status must be Approved or Rejected." });
            }

            await dbContext.SaveAsync(reqItem);
            return Results.Ok(new { message = $"Request {reqItem.Status.ToLower()} for {reqItem.FullName}." });
        })
        .WithName("ReviewOrganizerRequest");

    }
}
