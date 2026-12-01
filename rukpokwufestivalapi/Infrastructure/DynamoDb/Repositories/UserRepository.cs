// Infrastructure/DynamoDb/Repositories/UserRepository.cs
using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.DataModel;
using Amazon.DynamoDBv2.DocumentModel;
using Domain.Entities;
using Microsoft.AspNetCore.Identity;
using rukpokwufestivalapi.Domain.Repositories;

namespace Infrastructure.DynamoDb.Repositories
{
    public class UserRepository : IUserRepository
    {
        private readonly IDynamoDBContext _context;

        public UserRepository(IAmazonDynamoDB dynamoDbClient)
        {
            _context = new DynamoDBContextBuilder()
                .WithDynamoDBClient(() => dynamoDbClient)
                .ConfigureContext(config =>
                {
                    //config.TableNamePrefix = "FestivalApp_";
                    config.SkipVersionCheck = true;
                    config.Conversion = DynamoDBEntryConversion.V2;
                    config.ConsistentRead = false;
                    config.IgnoreNullValues = true;
                })
                .Build();
        }

        // Standard CRUD
        public async Task<ApplicationUser?> GetByIdAsync(string id)
        {
            return await _context.LoadAsync<ApplicationUser>(id);
        }

        public async Task<List<ApplicationUser>> GetAllAsync()
        {
            var conditions = new List<ScanCondition>();
            return await _context.ScanAsync<ApplicationUser>(conditions).GetRemainingAsync();
        }

        // Custom queries
        public async Task<List<ApplicationUser>> GetActiveUsersAsync()
        {
            var conditions = new List<ScanCondition>
            {
                new ScanCondition(nameof(ApplicationUser.IsActive), ScanOperator.Equal, true)
            };

            return await _context.ScanAsync<ApplicationUser>(conditions).GetRemainingAsync();
        }

        public async Task<List<ApplicationUser>> GetUsersByRoleAsync(string role)
        {
            // Note: This would be more efficient with a Global Secondary Index on Role
            var conditions = new List<ScanCondition>
            {
                new ScanCondition(nameof(ApplicationUser.Role), ScanOperator.Equal, role)
            };

            return await _context.ScanAsync<ApplicationUser>(conditions).GetRemainingAsync();
        }

        public async Task<ApplicationUser?> GetByEmailAsync(string email)
        {
            if (string.IsNullOrEmpty(email))
            {
                Console.WriteLine("❌ GetByEmailAsync: Email is null or empty");
                return null;
            }

            Console.WriteLine($"🔍 GetByEmailAsync: Searching for '{email}'");

            try
            {
                // ✅ Method 1: Search by raw Email (this works!)
                var conditions1 = new List<ScanCondition>
            {
            new ScanCondition(nameof(ApplicationUser.Email), ScanOperator.Equal, email)
            };
                var results1 = await _context.ScanAsync<ApplicationUser>(conditions1).GetRemainingAsync();

                if (results1.Any())
                {
                    Console.WriteLine($"✅ GetByEmailAsync: Found by Email: {email}");
                    return results1.First();
                }

                // ✅ Method 2: Search by NormalizedEmail (for future users)
                var normalizedEmail = email.ToUpperInvariant();
                Console.WriteLine($"🔍 GetByEmailAsync: Trying normalized: {normalizedEmail}");

                var conditions2 = new List<ScanCondition>
            {
            new ScanCondition(nameof(ApplicationUser.NormalizedEmail), ScanOperator.Equal, normalizedEmail)
            };
                var results2 = await _context.ScanAsync<ApplicationUser>(conditions2).GetRemainingAsync();

                if (results2.Any())
                {
                    Console.WriteLine($"✅ GetByEmailAsync: Found by NormalizedEmail: {normalizedEmail}");
                    return results2.First();
                }

                Console.WriteLine($"❌ GetByEmailAsync: No user found for '{email}'");
                return null;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ GetByEmailAsync: Error - {ex.Message}");
                throw;
            }
        }

        public async Task<List<ApplicationUser>> SearchUsersAsync(string searchTerm)
        {
            // Simple search - in production, consider using OpenSearch or Elasticsearch
            var conditions = new List<ScanCondition>
            {
                new ScanCondition(nameof(ApplicationUser.Email), ScanOperator.Contains, searchTerm)
            };

            return await _context.ScanAsync<ApplicationUser>(conditions).GetRemainingAsync();
        }

        public async Task<bool> UpdateUserStatusAsync(string userId, bool isActive)
        {
            var user = await _context.LoadAsync<ApplicationUser>(userId);
            if (user == null) return false;

            user.IsActive = isActive;
            user.UpdatedAt = DateTime.UtcNow;
            await _context.SaveAsync(user);
            return true;
        }

        public async Task<int> GetTotalUserCountAsync()
        {
            var allUsers = await _context.ScanAsync<ApplicationUser>(new List<ScanCondition>()).GetRemainingAsync();
            return allUsers.Count;
        }

        public async Task<List<ApplicationUser>> GetPagedUsersAsync(int page, int pageSize)
        {
            // Note: DynamoDB pagination is different - this is a simplified version
            var allUsers = await _context.ScanAsync<ApplicationUser>(new List<ScanCondition>()).GetRemainingAsync();
            return allUsers
                .OrderBy(u => u.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();
        }      

        public async Task CreateAsync(ApplicationUser user)
        {
            user.CreatedAt = DateTime.UtcNow;
            await _context.SaveAsync(user);
        }

        public async Task DeleteAsync(string id)
        {
            await _context.DeleteAsync<ApplicationUser>(id);
        }

        public async Task UpdateAsync(ApplicationUser user)
        {
            user.UpdatedAt = DateTime.UtcNow;
            await _context.SaveAsync(user);
        }
    }
}