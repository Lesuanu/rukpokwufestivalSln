using Application.Features.Authentication.RefreshToken;
using Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.Data;
using rukpokwufestivalapi.Domain.Authentication;
using System.Security.Claims;

namespace Application.Features.Authentication
{

    public class AuthServiceRegisterRequest
    {
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string? PhoneNumber { get; set; }
        public string? Role { get; set; } = string.Empty;
    }

    public class AuthServiceLoginRequest
    {
        public string Email { get; set; } = string.Empty;

        public string Password { get; set; } = string.Empty;
    }

    public class AuthServiceRefreshTokenRequest
    {
        public string Token { get; set; } = string.Empty;
        public string RefreshToken { get; set; } = string.Empty;
    }

    public class AuthServiceResponse
    {
        public string Token { get; set; } = string.Empty;
        public string RefreshToken { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public DateTime ExpiresAt { get; set; }
    }

    public interface IAuthService
    {
        Task<AuthServiceResponse> RegisterAsync(AuthServiceRegisterRequest request);
        Task<AuthServiceResponse> LoginAsync(AuthServiceLoginRequest request);
        Task<AuthServiceResponse> RefreshTokenAsync(AuthServiceRefreshTokenRequest request);
        Task LogoutAsync(string userId);
        Task<ApplicationUser?> GetUserByIdAsync(string userId);
    }


    public class AuthService : IAuthService
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly IJwtTokenGenerator _jwtTokenGenerator;
        private readonly ILogger<AuthService> _logger;

        public AuthService(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            RoleManager<IdentityRole> roleManager,
            IJwtTokenGenerator jwtTokenGenerator,
            ILogger<AuthService> logger)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _roleManager = roleManager;
            _jwtTokenGenerator = jwtTokenGenerator;
            _logger = logger;
        }

        public async Task<AuthServiceResponse> RegisterAsync(AuthServiceRegisterRequest request)
        {
            var existingUser = await _userManager.FindByEmailAsync(request.Email);
            if (existingUser != null)
                throw new InvalidOperationException("User already exists");

            var user = new ApplicationUser
            {
                UserName = request.Email,
                Email = request.Email,
                FirstName = request.FirstName,
                LastName = request.LastName
            };

            var result = await _userManager.CreateAsync(user, request.Password);
            if (!result.Succeeded)
            {
                var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                throw new InvalidOperationException($"Registration failed: {errors}");
            }

            // Validate and normalize the requested role
            var allowedRoles = new[] { "Attendee", "Performer", "Organizer", "Vendor", "Volunteer",};
            var assignedRole = !string.IsNullOrWhiteSpace(request.Role) &&
                               allowedRoles.Contains(request.Role, StringComparer.OrdinalIgnoreCase)
                ? allowedRoles.First(r => r.Equals(request.Role, StringComparison.OrdinalIgnoreCase))
                : "Attendee";
            // Assign default role
            if (!await _roleManager.RoleExistsAsync(assignedRole))
                await _roleManager.CreateAsync(new IdentityRole(assignedRole));

            await _userManager.AddToRoleAsync(user, assignedRole);

            var roles = await _userManager.GetRolesAsync(user);
            var token = _jwtTokenGenerator.GenerateToken(user, roles);
            var refreshToken = GenerateRefreshToken();

            user.RefreshToken = refreshToken;
            user.RefreshTokenExpiryTime = DateTime.UtcNow.AddDays(7);
            await _userManager.UpdateAsync(user);

            return new AuthServiceResponse
            {
                Token = token,
                RefreshToken = refreshToken,
                Email = user.Email ?? string.Empty,
                FirstName = user.FirstName,
                LastName = user.LastName,
                Role = roles.FirstOrDefault() ?? "Attendee",
                ExpiresAt = DateTime.UtcNow.AddHours(1)
            };
        }

        public async Task<AuthServiceResponse> LoginAsync(AuthServiceLoginRequest request)
        {
            var user = await _userManager.FindByEmailAsync(request.Email);
            if (user == null)
                throw new UnauthorizedAccessException("Invalid credentials");

            if (!user.IsActive)
                throw new UnauthorizedAccessException("Account deactivated");

            var result = await _signInManager.PasswordSignInAsync(
                user.UserName ?? string.Empty,
                request.Password,
                false,
                true);

            if (!result.Succeeded)
            {
                if (result.IsLockedOut)
                    throw new UnauthorizedAccessException("Account is locked out");
                throw new UnauthorizedAccessException("Invalid credentials");
            }

            var identityRoles = await _userManager.GetRolesAsync(user);
            var roles = (user.Roles ?? new List<string>())
                        .Union(identityRoles, StringComparer.OrdinalIgnoreCase)
                        .ToList();
            if (roles.Count == 0)
            {
                roles.Add("Attendee");
            }
            var token = _jwtTokenGenerator.GenerateToken(user, roles);
            var refreshToken = GenerateRefreshToken();

            user.RefreshToken = refreshToken;
            user.RefreshTokenExpiryTime = DateTime.UtcNow.AddDays(7);
            user.LastLoginAt = DateTime.UtcNow;
            await _userManager.UpdateAsync(user);

            return new AuthServiceResponse
            {
                Token = token,
                RefreshToken = refreshToken,
                Email = user.Email ?? string.Empty,
                FirstName = user.FirstName,
                LastName = user.LastName,
                Role = roles.FirstOrDefault() ?? "Attendee",
                ExpiresAt = DateTime.UtcNow.AddHours(1)
            };
        }

        public async Task<AuthServiceResponse> RefreshTokenAsync(AuthServiceRefreshTokenRequest request)
        {
            var principal = _jwtTokenGenerator.ValidateToken(request.Token);
            if (principal == null)
                throw new UnauthorizedAccessException("Invalid token");

            var userId = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userId))
                throw new UnauthorizedAccessException("Invalid token");

            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
                throw new UnauthorizedAccessException("User not found");

            if (user.RefreshToken != request.RefreshToken ||
                user.RefreshTokenExpiryTime <= DateTime.UtcNow)
                throw new UnauthorizedAccessException("Invalid refresh token");

            var roles = await _userManager.GetRolesAsync(user);
            var newToken = _jwtTokenGenerator.GenerateToken(user, roles);
            var newRefreshToken = GenerateRefreshToken();

            user.RefreshToken = newRefreshToken;
            user.RefreshTokenExpiryTime = DateTime.UtcNow.AddDays(7);
            await _userManager.UpdateAsync(user);

            return new AuthServiceResponse
            {
                Token = newToken,
                RefreshToken = newRefreshToken,
                Email = user.Email ?? string.Empty,
                FirstName = user.FirstName,
                LastName = user.LastName,
                Role = roles.FirstOrDefault() ?? "User",
                ExpiresAt = DateTime.UtcNow.AddHours(1)
            };
        }

        public async Task LogoutAsync(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user != null)
            {
                user.RefreshToken = null;
                user.RefreshTokenExpiryTime = null;
                await _userManager.UpdateAsync(user);
                await _signInManager.SignOutAsync();
            }
        }

        public async Task<ApplicationUser?> GetUserByIdAsync(string userId)
        {
            return await _userManager.FindByIdAsync(userId);
        }

        private string GenerateRefreshToken()
        {
            var randomNumber = new byte[32];
            using var rng = System.Security.Cryptography.RandomNumberGenerator.Create();
            rng.GetBytes(randomNumber);
            return Convert.ToBase64String(randomNumber);
        }

        
    }
}
   




















   
    