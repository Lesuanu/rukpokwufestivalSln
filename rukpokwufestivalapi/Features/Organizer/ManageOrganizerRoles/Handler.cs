using Application.Organizer.Requests;
using Application.Organizer.Responses;
using Domain.Entities;
using Microsoft.AspNetCore.Identity;

public class ManageUserRolesHandler
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;

    public ManageUserRolesHandler(
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole> roleManager)
    {
        _userManager = userManager;
        _roleManager = roleManager;
    }

    public async Task<ManageUserRolesResponse?> HandleAsync(string userId, ManageUserRolesRequest request)
    {
        var targetUser = await _userManager.FindByIdAsync(userId);
        if (targetUser is null) return null;

        var normalizedRoles = request.Roles
            .Select(r => char.ToUpperInvariant(r.Trim()[0]) + r.Trim()[1..].ToLowerInvariant())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (normalizedRoles.Count == 0)
            normalizedRoles.Add("Attendee");

        // 1. Sync ASP.NET Identity Roles (Add missing, remove unchecked)
        var currentIdentityRoles = await _userManager.GetRolesAsync(targetUser);

        foreach (var role in normalizedRoles)
        {
            if (!await _roleManager.RoleExistsAsync(role))
                await _roleManager.CreateAsync(new IdentityRole(role));

            if (!currentIdentityRoles.Contains(role, StringComparer.OrdinalIgnoreCase))
                await _userManager.AddToRoleAsync(targetUser, role);
        }

        foreach (var existingRole in currentIdentityRoles.ToList())
        {
            if (!normalizedRoles.Contains(existingRole, StringComparer.OrdinalIgnoreCase))
                await _userManager.RemoveFromRoleAsync(targetUser, existingRole);
        }

        // 2. Sync ApplicationUser.Roles list
        targetUser.Roles = normalizedRoles;
        await _userManager.UpdateAsync(targetUser);

        return new ManageUserRolesResponse(
            Message: $"Updated roles for {targetUser.Email}.",
            Roles: targetUser.Roles
        );
    }
}