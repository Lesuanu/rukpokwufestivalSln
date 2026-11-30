using Application.Features.Authentication.Register;
using Domain.Entities;
using Microsoft.AspNetCore.Identity;

public interface IRegisterHandler
{
    Task<RegisterResponse> HandleAsync(RegisterRequest request);
}

public class RegisterHandler : IRegisterHandler
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;

    public RegisterHandler(UserManager<ApplicationUser> userManager, RoleManager<IdentityRole> roleManager)
    {
        _userManager = userManager;
        _roleManager = roleManager;

    }

    public async Task<RegisterResponse> HandleAsync(RegisterRequest request)
    {
        if (request.Password != request.ConfirmPassword)
        {
            return new RegisterResponse
            {
                Success = false,
                ErrorMessage = "Passwords do not match."
            };
        }

        // Validate and normalize the requested role
        var allowedRoles = new[] { "Attendee", "Performer", "Organizer", "Vendor", "Volunteer" };
        var assignedRole = !string.IsNullOrWhiteSpace(request.Role) &&
                           allowedRoles.Contains(request.Role, StringComparer.OrdinalIgnoreCase)
            ? allowedRoles.First(r => r.Equals(request.Role, StringComparison.OrdinalIgnoreCase))
            : "Attendee";

        var newUser = new ApplicationUser
        {
            Id = Guid.NewGuid().ToString(),
            UserName = request.Email,
            Email = request.Email,
            NormalizedEmail = request.Email.ToUpperInvariant(),
            FirstName = request.FirstName,
            LastName = request.LastName,
            PhoneNumber = request.PhoneNumber,
            Role = assignedRole // <-- Set the Role property on ApplicationUser
        };

        var result = await _userManager.CreateAsync(newUser, request.Password);

        if (!result.Succeeded)
        {
            var errorMessages = string.Join(" ", result.Errors.Select(e => e.Description));
            return new RegisterResponse
            {
                Success = false,
                ErrorMessage = errorMessages
            };
        }

        // Optional: If your Identity setup also uses RoleStore / AddToRoleAsync, uncomment below:
        // await _userManager.AddToRoleAsync(newUser, assignedRole);

        if (!await _roleManager.RoleExistsAsync(assignedRole))
        {
            await _roleManager.CreateAsync(new IdentityRole(assignedRole));
        }

        await _userManager.AddToRoleAsync(newUser, assignedRole);

        return new RegisterResponse
        {
            Success = true,
            ErrorMessage = "User registered successfully!"
        };
        
    }

}