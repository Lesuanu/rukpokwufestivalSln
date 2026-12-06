// Features/Authentication/AuthEndpoints.cs
using Amazon.Auth.AccessControlPolicy;
using Application.Features.Authentication;
using Application.Features.Authentication.PromoteOrganizer;
using Application.Features.Authentication.RefreshToken;
using Application.Features.Authentication.Register;
using Domain.Entities;
using FluentValidation;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using rukpokwufestivalapi.Domain.Authentication;
using rukpokwufestivalapi.Features.Authentication.Login;
using Stripe.Forwarding;
using System.IdentityModel.Tokens.Jwt;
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
            group.MapPost("/login", async ([FromBody] LoginRequest request, IAuthService authService) =>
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

            group.MapPost("/add-role", async (
                [FromBody] AddRoleRequest request,
                ClaimsPrincipal principal,
                [FromServices] UserManager<ApplicationUser> userManager,
                [FromServices] IJwtTokenGenerator jwtService) =>
            {
                var allowedPublicRoles = new[] { "Attendee", "Performer", "Vendor", "Volunteer" };
                var requestedRole = allowedPublicRoles.FirstOrDefault(r =>
                    string.Equals(r, request.Role?.Trim(), StringComparison.OrdinalIgnoreCase));

                if (requestedRole is null)
                {
                    return Results.BadRequest(new { message = "Invalid or restricted role requested." });
                }

                var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier)
                             ?? principal.FindFirstValue(JwtRegisteredClaimNames.Sub);

                var user = !string.IsNullOrWhiteSpace(userId)
                    ? await userManager.FindByIdAsync(userId)
                    : null;

                if (user is null)
                    return Results.NotFound(new { message = "User not found." });

                user.Roles ??= new List<string>();
                if (!user.Roles.Contains(requestedRole, StringComparer.OrdinalIgnoreCase))
                {
                    user.Roles.Add(requestedRole);
                    await userManager.UpdateAsync(user);
                }

                // Issue a fresh JWT token with the updated roles so Angular updates immediately
                var newToken = jwtService.GenerateToken(user, user.Roles);

                return Results.Ok(new
                {
                    token = newToken,
                    roles = user.Roles,
                    message = $"Role '{requestedRole}' added to your profile."
                });
            })
                .RequireAuthorization()
                .WithName("AddUserRole");

            group.MapPost("/remove-role", async (
                [FromBody] AddRoleRequest request,
                ClaimsPrincipal principal,
                [FromServices] UserManager<ApplicationUser> userManager) =>
            {
                var removablePublicRoles = new[] { "Performer", "Vendor", "Volunteer" };
                var targetRole = removablePublicRoles.FirstOrDefault(r =>
                    string.Equals(r, request.Role?.Trim(), StringComparison.OrdinalIgnoreCase));

                if (targetRole is null)
                {
                    return Results.BadRequest(new { message = "This role cannot be removed from self-service profile." });
                }

                var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier)
                             ?? principal.FindFirstValue(JwtRegisteredClaimNames.Sub);

                var user = !string.IsNullOrWhiteSpace(userId)
                    ? await userManager.FindByIdAsync(userId)
                    : null;

                if (user is null)
                    return Results.NotFound(new { message = "User not found." });

                user.Roles ??= new List<string>();
                user.Roles.RemoveAll(r => string.Equals(r, targetRole, StringComparison.OrdinalIgnoreCase));

                // Always ensure the user keeps at least 'Attendee' as a fallback role
                if (user.Roles.Count == 0)
                {
                    user.Roles.Add("Attendee");
                }

                await userManager.UpdateAsync(user);

                return Results.Ok(new
                {
                    roles = user.Roles,
                    message = $"Role '{targetRole}' removed. Log out and log back in to refresh your session."
                });
            })
                .RequireAuthorization()
                .WithName("RemoveUserRole");

        }
        public record AddRoleRequest(string Role);

    }
}

        /*group.MapGet("/api/user/current", async (
        ClaimsPrincipal principal,
        [FromServices] UserManager<ApplicationUser> userManager) =>
        {
            var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier)
                         ?? principal.FindFirstValue(JwtRegisteredClaimNames.Sub);

            var email = principal.FindFirstValue(ClaimTypes.Email)
                        ?? principal.FindFirstValue(JwtRegisteredClaimNames.Email);

            ApplicationUser? user = null;

            if (!string.IsNullOrWhiteSpace(userId))
            {
                user = await userManager.FindByIdAsync(userId);
            }

            if (user is null && !string.IsNullOrWhiteSpace(email))
            {
                user = await userManager.FindByEmailAsync(email);
            }

            if (user is null)
            {
                return Results.NotFound(new { message = "Current user not found." });
            }

            var firstName = !string.IsNullOrWhiteSpace(user.FirstName)
                ? user.FirstName.Trim()
                : (user.Email?.Split('@')[0] ?? string.Empty);

            var lastName = user.LastName?.Trim() ?? string.Empty;
            var fullName = $"{firstName} {lastName}".Trim();

            return Results.Ok(new
            {
                name = fullName,
                firstName,


                lastName,
                email = user.Email ?? string.Empty
            });
         })
            .RequireAuthorization()
            .WithName("GetCurrentUser");*/

    


