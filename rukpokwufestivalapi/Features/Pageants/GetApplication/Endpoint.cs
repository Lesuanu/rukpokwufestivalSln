using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;

namespace rukpokwufestivalapi.Features.Pageants.GetApplications;

public static class GetPageantApplicationsEndpoint
{
    public static void MapGetPageantApplicationsEndpoint(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/pageant", async (
            [FromServices] GetPageantApplicationsHandler handler,
            ClaimsPrincipal user) =>
        {
            try
            {
                var applications = await handler.HandleAsync(user);
                return Results.Ok(applications);
            }
            catch (UnauthorizedAccessException)
            {
                return Results.Unauthorized();
            }
            catch (Exception)
            {
                return Results.Problem("An error occurred while retrieving applications.");
            }
        })
        .RequireAuthorization()
        .WithName("GetMyPageantApplications")
        .WithTags("Pageants");
    }
}
