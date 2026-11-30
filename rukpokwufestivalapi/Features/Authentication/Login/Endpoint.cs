// Features/Authentication/Login/Endpoint.cs
using Microsoft.AspNetCore.Mvc;
using rukpokwufestivalapi.Features.Authentication.Login;
using rukpokwufestivalapi.Features.Authentication.Login.Application.Features.Authentication.Login;

namespace Application.Features.Authentication.Login
{
    public static class LoginEndpoint
    {
        public static void MapLoginEndpoint(this IEndpointRouteBuilder routes)
        {
            routes.MapPost("/api/auth/login", async (
                [FromBody] LoginRequest request,
                ILoginHandler handler) =>
            {
                var response = await handler.HandleAsync(request);

                if (!response.Success)
                {
                    return Results.Unauthorized();
                }

                return Results.Ok(response);
            })
            .WithName("Login")
            .WithTags("Authentication")
            .AllowAnonymous();
        }
    }
}