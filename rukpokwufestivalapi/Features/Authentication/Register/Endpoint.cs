using Application.Features.Authentication.Register;
using Microsoft.AspNetCore.Mvc;

namespace rukpokwufestivalapi.Features.Authentication.Register
{
    public static class Endpoint
    {
        public static void MapRegisterEndpoint(this IEndpointRouteBuilder routes)
        {
            routes.MapPost("/auth/register", async (
                [FromBody] RegisterRequest request,
                IRegisterHandler handler) =>
            {
                var response = await handler.HandleAsync(request);

                if (!response.Success)
                {
                    // Returns a 400 Bad Request with the reason why it failed
                    return Results.BadRequest(new { message = response.ErrorMessage });
                }

                return Results.Ok(response);
            })
            .WithName("Register")
            .WithTags("Authentication")
            .AllowAnonymous();
        }
    }
}
