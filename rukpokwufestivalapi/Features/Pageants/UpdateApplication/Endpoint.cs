using System.Security.Claims;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;

namespace rukpokwufestivalapi.Features.Pageants.UpdateApplication;

public static class UpdatePageantApplicationEndpoint
{
    public static void MapUpdatePageantApplicationEndpoint(this IEndpointRouteBuilder app)
    {
        app.MapPut("/api/pageant/{id}", async (
            [FromRoute] string id,
            [FromBody] UpdatePageantApplicationRequest request,
            [FromServices] IValidator<UpdatePageantApplicationRequest> validator,
            [FromServices] UpdatePageantApplicationHandler handler,
            ClaimsPrincipal user) =>
        {
            var validationResult = await validator.ValidateAsync(request);
            if (!validationResult.IsValid)
            {
                return Results.ValidationProblem(validationResult.ToDictionary());
            }

            try
            {
                var response = await handler.HandleAsync(id, request, user);
                return Results.Ok(response);
            }
            catch (KeyNotFoundException)
            {
                return Results.NotFound(new { message = "Pageant application not found." });
            }
            catch (UnauthorizedAccessException)
            {
                return Results.Forbid();
            }
            catch (Exception)
            {
                return Results.Problem("An error occurred while updating the application.");
            }
        })
        .RequireAuthorization(policy => policy.RequireRole("Performer"))
        .WithName("UpdatePageantApplication")
        .WithTags("Pageants");
    }
}
