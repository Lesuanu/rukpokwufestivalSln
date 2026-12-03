// Features/Authentication/AuthEndpoints.cs
using Application.Features.Authentication;
using Application.Features.Authentication.PromoteOrganizer;
using Application.Features.Authentication.RefreshToken;
using Application.Features.Authentication.Register;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using rukpokwufestivalapi.Features.Authentication.Login;
using System.Security.Claims;

namespace rukpokwufestivalapi.Features.Authentication
{
    public static class AuthEndpoints
    {
        public static void MapAuthEndpoints(this IEndpointRouteBuilder routes)
        {
            var group = routes.MapGroup("/api/auth")
                .WithTags("Authentication");          

            // Login Endpoint
            group.MapPost("/login", async ([FromBody] LoginRequest request,IAuthService authService) =>
            {
                try
                {
                    // Map from feature DTO to service DTO
                    var serviceRequest = new AuthServiceLoginRequest
                    {
                        Email = request.Email,
                        Password = request.Password
                    };

                    var response = await authService.LoginAsync(serviceRequest);
                    return Results.Ok(response);
                }
                catch (UnauthorizedAccessException)
                {
                    return Results.Unauthorized();
                }
                catch (Exception ex)
                {
                    return Results.BadRequest(new { message = ex.Message });
                }
            })
            .AllowAnonymous()
            .WithName("Login")
            .WithTags("Authentication")
            .Produces<AuthServiceResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized);



            // Register Endpoint
            group.MapPost("/register", async (
                [FromBody] RegisterRequest request,
                IAuthService authService) =>
            {
                try
                {
                    var serviceRequest = new AuthServiceRegisterRequest
                    {
                        Email = request.Email,
                        Password = request.Password,
                        FirstName = request.FirstName,
                        LastName = request.LastName,
                        PhoneNumber = request.PhoneNumber,
                        Role = request.Role
                    };

                    var response = await authService.RegisterAsync(serviceRequest);
                    return Results.Ok(response);
                }
                catch (InvalidOperationException ex)
                {
                    return Results.BadRequest(new { message = ex.Message });
                }
            })
            .AllowAnonymous()
            .WithName("Register")
            .WithTags("Authentication")
            .Produces<AuthServiceResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest);


            // Refresh Token Endpoint
            group.MapPost("/refresh", async (
                [FromBody] RefreshTokenRequest request,
                IAuthService authService) =>
            {
                try
                {
                    var serviceRequest = new AuthServiceRefreshTokenRequest
                    {
                        Token = request.Token,
                        RefreshToken = request.RefreshToken
                    };

                    var response = await authService.RefreshTokenAsync(serviceRequest);
                    return Results.Ok(response);
                }
                catch (UnauthorizedAccessException)
                {
                    return Results.Unauthorized();
                }
            })
            .AllowAnonymous()
            .WithName("RefreshToken")
            .WithTags("Authentication")
            .Produces<AuthServiceResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized);


            // Logout Endpoint
            group.MapPost("/logout", async (HttpContext httpContext, IAuthService authService) =>
            {
                var userId = httpContext.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userId))
                    return Results.Unauthorized();

                await authService.LogoutAsync(userId);
                return Results.Ok(new { message = "Logged out successfully" });
            })
            .RequireAuthorization()
            .WithName("Logout")
            .WithTags("Authentication")
            .Produces(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized);


            // Get Current User Endpoint
            group.MapGet("/me", async (HttpContext httpContext, IAuthService authService) =>
            {
                var userId = httpContext.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userId))
                    return Results.Unauthorized();

                var user = await authService.GetUserByIdAsync(userId);
                if (user == null)
                    return Results.NotFound();

                return Results.Ok(new
                {
                    user.Id,
                    user.Email,
                    user.FirstName,
                    user.LastName,
                    user.IsActive,
                    user.CreatedAt
                });
            })
            .RequireAuthorization()
            .WithName("GetCurrentUser")
            .WithTags("Authentication")
            .Produces<AuthServiceResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized);

            // POST /api/auth/promote-organizer
            group.MapPost("/promote-organizer", async (
                [FromBody] PromoteOrganizerRequest request,
                [FromServices] IValidator<PromoteOrganizerRequest> validator,
                [FromServices] PromoteOrganizerHandler handler) =>
            {
                var validation = await validator.ValidateAsync(request);
                if (!validation.IsValid)
                {
                    return Results.ValidationProblem(validation.ToDictionary());
                }

                var (statusCode, body) = await handler.HandleAsync(request);
                return Results.Json(body, statusCode: statusCode);
            })
            .AllowAnonymous()
            .WithName("PromoteOrganizer");
        }
    }
}