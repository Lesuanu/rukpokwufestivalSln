// Domain/Entities/PageantApplication.cs
using Amazon.DynamoDBv2.DataModel;

namespace rukpokwufestivalapi.Domain.Entities
{
    [DynamoDBTable("PageantApplications")] // The table name in AWS
    public class PageantApplication
    {
        [DynamoDBHashKey]
        public string Id { get; set; } = Guid.NewGuid().ToString();

        [DynamoDBGlobalSecondaryIndexHashKey("UserId-Index")]
        public string UserId { get; set; } = string.Empty;

        public string Category { get; set; } = string.Empty; // Mr or Miss Rukpokwu
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public int Age { get; set; } 
        public string Statement { get; set; } = string.Empty;
        public DateTime SubmittedAt { get; set; } = DateTime.UtcNow;
        public List<string> Images { get; set; } = new();

        // --- Added / Managed by Organizer & Public Voting ---
        //public bool IsApproved { get; set; } = false;          // True = visible on public Contestants page
        public int Votes { get; set; } = 0;
        public string? ContestantNumber { get; set; }          // e.g. "01"
        public string? Hometown { get; set; }
        public string? Talent { get; set; }
        public string? Quote { get; set; }
        public string? SocialHandle { get; set; }
        public bool IsFeatured { get; set; } = false;

    }
}