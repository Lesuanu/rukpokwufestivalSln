
using Amazon.DynamoDBv2.DataModel;
using Microsoft.AspNetCore.Identity;
using rukpokwufestivalapi.Models;
/*
namespace Domain.Entities
{
    public class ApplicationUser : IdentityUser
    {
        // Add custom properties
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public bool IsActive { get; set; } = true;
        public string? RefreshToken { get; set; }
        public DateTime? RefreshTokenExpiryTime { get; set; }

        // Navigation properties for your domain
        public List<Festival> CreatedFestivals { get; set; } = new();
        public List<Ticket> Tickets { get; set; } = new();
    }
}
*/

namespace Domain.Entities
{
    [DynamoDBTable("FestivalApp_Users")]
    public class ApplicationUser : IdentityUser
    {
        public ApplicationUser()
        {
            Id = Guid.NewGuid().ToString();
            Roles = new List<string>();
            CreatedAt = DateTime.UtcNow;
            IsActive = true;
        }
        [DynamoDBHashKey("Id")]
        public override string Id { get; set; } = Guid.NewGuid().ToString();

        [DynamoDBProperty]
        public string FirstName { get; set; } = string.Empty;

        [DynamoDBProperty]
        public string LastName { get; set; } = string.Empty;

        [DynamoDBProperty]
        public DateTime CreatedAt { get; set; }

        [DynamoDBProperty]
        public DateTime? UpdatedAt { get; set; }

        [DynamoDBProperty]
        public DateTime? LastLoginAt { get; set; }

        [DynamoDBProperty]
        public bool IsActive { get; set; } = true;

        [DynamoDBProperty]
        public string? RefreshToken { get; set; }

        [DynamoDBProperty]
        public DateTime? RefreshTokenExpiryTime { get; set; }

        // These are already in IdentityUser, but we need to ensure they're mapped
        [DynamoDBProperty]
        public override string? UserName { get; set; }

        [DynamoDBProperty]
        public override string? Email { get; set; }

        [DynamoDBProperty]
        public override string? PhoneNumber { get; set; }

        [DynamoDBProperty]
        public override bool EmailConfirmed { get; set; }

        [DynamoDBProperty]
        public override bool PhoneNumberConfirmed { get; set; }

        [DynamoDBProperty]
        public override bool TwoFactorEnabled { get; set; }

        [DynamoDBProperty]
        public override DateTimeOffset? LockoutEnd { get; set; }

        [DynamoDBProperty]
        public override bool LockoutEnabled { get; set; }

        [DynamoDBProperty]
        public override int AccessFailedCount { get; set; }

        [DynamoDBProperty]
        public override string? NormalizedEmail { get; set; }

        [DynamoDBProperty("PasswordHash")] // Password hash is stored, but we don't map it directly
        public override string? PasswordHash { get; set; }

        [DynamoDBProperty]
        public List<string> Roles { get; set; } = new List<string>();

        [DynamoDBIgnore]
        public string Role
        {
            get => Roles?.FirstOrDefault() ?? "User";
            set
            {
                Roles ??= new List<string>();
                if (!Roles.Contains(value))
                    Roles.Add(value);
            }
        }
    }
}
