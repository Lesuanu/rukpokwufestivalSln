// Infrastructure/Identity/DynamoDbUserStore.cs
using Amazon.DynamoDBv2.Model;
using Domain.Entities;
using Microsoft.AspNetCore.Identity;
using rukpokwufestivalapi.Domain.Repositories;

namespace Infrastructure.Identity
{
    public class DynamoDbUserStore : IUserStore<ApplicationUser>, IUserEmailStore<ApplicationUser>, 
        IUserPasswordStore<ApplicationUser>, IUserRoleStore<ApplicationUser>
    {
        private readonly IUserRepository _userRepository;

        public DynamoDbUserStore(IUserRepository userRepository)
        {
            _userRepository = userRepository;
        }

        public async Task<IdentityResult> CreateAsync(ApplicationUser user, CancellationToken cancellationToken)
        {
            if (user == null) throw new ArgumentNullException(nameof(user));

            if (string.IsNullOrEmpty(user.Email))
                throw new InvalidOperationException("Email is required");

            if (string.IsNullOrEmpty(user.UserName))
                user.UserName = user.Email;

            // ✅ Set normalized fields
            user.NormalizedEmail = user.Email.ToUpperInvariant();
            user.NormalizedUserName = user.UserName.ToUpperInvariant();
            user.UserName = user.Email;
            user.CreatedAt = DateTime.UtcNow;
            user.IsActive = true;
            user.Roles ??= new List<string>();

            var existingUser = await _userRepository.GetByEmailAsync(user.Email);
            if (existingUser != null)
                return IdentityResult.Failed(new IdentityError { Code = "DuplicateEmail", Description = "User with this email already exists." });

            await _userRepository.CreateAsync(user);
            return IdentityResult.Success;
        }

        public async Task<IdentityResult> DeleteAsync(ApplicationUser user, CancellationToken cancellationToken)
        {
            await _userRepository.DeleteAsync(user.Id);
            return IdentityResult.Success;
        }

        public async Task<ApplicationUser?> FindByIdAsync(string userId, CancellationToken cancellationToken)
        {
            return await _userRepository.GetByIdAsync(userId);
        }

        public async Task<ApplicationUser?> FindByNameAsync(string normalizedUserName, CancellationToken cancellationToken)
        {
            return await _userRepository.GetByEmailAsync(normalizedUserName);
        }

        public Task<string?> GetNormalizedUserNameAsync(ApplicationUser user, CancellationToken cancellationToken)
        {
            return Task.FromResult(user.NormalizedUserName);
        }

        public Task<string> GetUserIdAsync(ApplicationUser user, CancellationToken cancellationToken)
        {
            return Task.FromResult(user.Id);
        }

        public Task<string?> GetUserNameAsync(ApplicationUser user, CancellationToken cancellationToken)
        {
            return Task.FromResult(user.UserName);
        }

        public Task SetNormalizedUserNameAsync(ApplicationUser user, string? normalizedName, CancellationToken cancellationToken)
        {
            user.NormalizedUserName = normalizedName;
            return Task.CompletedTask;
        }

        public Task SetUserNameAsync(ApplicationUser user, string? userName, CancellationToken cancellationToken)
        {
            user.UserName = userName;
            return Task.CompletedTask;
        }

        public async Task<IdentityResult> UpdateAsync(ApplicationUser user, CancellationToken cancellationToken)
        {
            await _userRepository.UpdateAsync(user);
            return IdentityResult.Success;
        }

        // IUserPasswordStore implementation
        public Task<string?> GetPasswordHashAsync(ApplicationUser user, CancellationToken cancellationToken)
        {
            var passwordHash = user.PasswordHash;
            return Task.FromResult(user.PasswordHash);
        }

        public Task<bool> HasPasswordAsync(ApplicationUser user, CancellationToken cancellationToken)
        {
            return Task.FromResult(!string.IsNullOrEmpty(user.PasswordHash));
        }

        public Task SetPasswordHashAsync(ApplicationUser user, string? passwordHash, CancellationToken cancellationToken)
        {
            user.PasswordHash = passwordHash;
            return Task.CompletedTask;
        }

        public Task<string?> GetEmailAsync(ApplicationUser user, CancellationToken cancellationToken)
        {
            return Task.FromResult(user.Email);
        }

        public Task SetEmailAsync(ApplicationUser user, string email, CancellationToken cancellationToken)
        {
            user.Email = email;
            return Task.CompletedTask;
        }

        public Task<string> GetNormalizedEmailAsync(ApplicationUser user, CancellationToken cancellationToken)
        {
            return Task.FromResult(user.Email?.ToUpper());
        }

        public Task SetNormalizedEmailAsync(ApplicationUser user, string normalizedEmail, CancellationToken cancellationToken)
        {
            // Handle saving the normalized email if necessary
            return Task.CompletedTask;
        }

        public async Task<ApplicationUser?> FindByEmailAsync(string normalizedEmail, CancellationToken cancellationToken)
        {
            // TODO: Query DynamoDB using your DB Client context here
            // Example: scan or query where NormalizedEmail == normalizedEmail
            cancellationToken.ThrowIfCancellationRequested();

            if (string.IsNullOrEmpty(normalizedEmail))
            {
                throw new ArgumentNullException(nameof(normalizedEmail));
            }

            // Call the method that is already defined in your repository interface
            //return await _userRepository.GetByEmailAsync(normalizedEmail);
            var user = await _userRepository.GetByEmailAsync(normalizedEmail);
            //return user ?? throw new InvalidOperationException($"User with email {normalizedEmail} was not found.");
            return user;
            
        }

        // These two can just return defaults if you aren't doing confirmation workflows yet:
        public Task<bool> GetEmailConfirmedAsync(ApplicationUser user, CancellationToken cancellationToken) => Task.FromResult(true);
        public Task SetEmailConfirmedAsync(ApplicationUser user, bool confirmed, CancellationToken cancellationToken) => Task.CompletedTask;


        // ============ IUserRoleStore Methods ============
        public async Task AddToRoleAsync(ApplicationUser user, string roleName, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (user == null) throw new ArgumentNullException(nameof(user));
            if (string.IsNullOrEmpty(roleName)) throw new ArgumentNullException(nameof(roleName));

            // Initialize roles list if null
            user.Roles ??= new List<string>();

            // Add role if not already present
            if (!user.Roles.Contains(roleName))
            {
                user.Roles.Add(roleName);
                await _userRepository.UpdateAsync(user);
            }
        }

        public async Task RemoveFromRoleAsync(ApplicationUser user, string roleName, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (user == null) throw new ArgumentNullException(nameof(user));
            if (string.IsNullOrEmpty(roleName)) throw new ArgumentNullException(nameof(roleName));

            user.Roles ??= new List<string>();

            if (user.Roles.Contains(roleName))
            {
                user.Roles.Remove(roleName);
                await _userRepository.UpdateAsync(user);
            }
        }

        public async Task<IList<string>> GetRolesAsync(ApplicationUser user, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (user == null) throw new ArgumentNullException(nameof(user));

            user.Roles ??= new List<string>();
            return await Task.FromResult(user.Roles);
        }

        public async Task<bool> IsInRoleAsync(ApplicationUser user, string roleName, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (user == null) throw new ArgumentNullException(nameof(user));
            if (string.IsNullOrEmpty(roleName)) return false;

            user.Roles ??= new List<string>();
            return await Task.FromResult(user.Roles.Contains(roleName));
        }

        public async Task<IList<ApplicationUser>> GetUsersInRoleAsync(string roleName, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (string.IsNullOrEmpty(roleName)) return new List<ApplicationUser>();

            // Get all users and filter by role
            var allUsers = await _userRepository.GetAllAsync();
            return allUsers.Where(u => u.Roles != null && u.Roles.Contains(roleName)).ToList();
        }


        public void Dispose()
        {
            // Nothing to dispose
        }
    }
}