using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;

namespace rukpokwufestivalapi.Features.Pageants.DeleteApplication;

public static class DeletePageantApplicationEndpoint
{
    public static void MapDeletePageantApplicationEndpoint(this IEndpointRouteBuilder app)
    {
        app.MapDelete("/api/pageant/{id}", async (
            [FromRoute] string id,
            [FromServices] DeletePageantApplicationHandler handler,
            ClaimsPrincipal user) =>
        {
            try
            {
                await handler.HandleAsync(id, user);
                return Results.NoContent(); // 204 No Content on successful delete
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
                return Results.Problem("An error occurred while deleting the application.");
            }
        })
        .RequireAuthorization(policy => policy.RequireRole("Performer"))
        .WithName("DeletePageantApplication")
        .WithTags("Pageants");
    }
}
