using System.Security.Cryptography;
using System.Text;
using Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace Application.Features.Authentication.PromoteOrganizer;

public class PromoteOrganizerHandler
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly IConfiguration _configuration;

    public PromoteOrganizerHandler(
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole> roleManager,
        IConfiguration configuration)
    {
        _userManager = userManager;
        _roleManager = roleManager;
        _configuration = configuration;
    }

    public async Task<(int StatusCode, PromoteOrganizerResponse Body)> HandleAsync(PromoteOrganizerRequest request)
    {
        var configuredKey = _configuration["Admin:SetupKey"];
        if (string.IsNullOrWhiteSpace(configuredKey))
        {
            return (StatusCodes.Status500InternalServerError,
                new PromoteOrganizerResponse(false, "Admin setup key is not configured on the server."));
        }

        // Constant-time comparison to prevent timing attacks
        var providedBytes = Encoding.UTF8.GetBytes(request.SecretKey);
        var expectedBytes = Encoding.UTF8.GetBytes(configuredKey);
        if (providedBytes.Length != expectedBytes.Length ||
            !CryptographicOperations.FixedTimeEquals(providedBytes, expectedBytes))
        {
            return (StatusCodes.Status401Unauthorized,
                new PromoteOrganizerResponse(false, "Invalid admin secret key."));
        }

        var user = await _userManager.FindByEmailAsync(request.Email.Trim());
        if (user is null)
        {
            return (StatusCodes.Status404NotFound,
                new PromoteOrganizerResponse(false, $"No user found with email '{request.Email}'."));
        }

        const string organizerRole = "Organizer";

        if (!await _roleManager.RoleExistsAsync(organizerRole))
        {
            await _roleManager.CreateAsync(new IdentityRole(organizerRole));
        }

        if (!await _userManager.IsInRoleAsync(user, organizerRole))
        {
            var addResult = await _userManager.AddToRoleAsync(user, organizerRole);
            if (!addResult.Succeeded)
            {
                var errors = string.Join(" ", addResult.Errors.Select(e => e.Description));
                return (StatusCodes.Status400BadRequest,
                    new PromoteOrganizerResponse(false, errors));
            }
        }

        // Ensure primary Role property reflects Organizer so JWT role claim is Organizer
        user.Roles ??= new List<string>();
        if (!user.Roles.Contains(organizerRole, StringComparer.OrdinalIgnoreCase))
        {
            user.Roles.Add(organizerRole);
        }
        await _userManager.UpdateAsync(user);

        var updatedRoles = await _userManager.GetRolesAsync(user);

        return (StatusCodes.Status200OK,
            new PromoteOrganizerResponse(
                Success: true,
                Message: $"{user.Email} has been promoted to Organizer. Have them log out and log back in.",
                Email: user.Email,
                Roles: updatedRoles
            ));
    }
}
