using Amazon.DynamoDBv2.DataModel;

namespace rukpokwufestivalapi.Domain.Entities;

[DynamoDBTable("PageantEditions")]
public class PageantEdition
{
    [DynamoDBHashKey]
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Title { get; set; } = string.Empty;         // e.g. "Miss Rukpokwu 2025"
    public string Category { get; set; } = string.Empty;      // "Miss Rukpokwu" | "Mr Rukpokwu"
    public int Year { get; set; }                             // e.g. 2025, 2026
    public string Status { get; set; } = "Upcoming";          // "Upcoming" | "Ongoing" | "Completed"
    public string WinnerName { get; set; } = string.Empty;    // e.g. "Amara Nwosu" (or "TBA")
    public string Hometown { get; set; } = string.Empty;
    public string Quote { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;       // Short card description
    public string FullStory { get; set; } = string.Empty;     // Detailed biography / pageant story
    public List<string> Achievements { get; set; } = new();
    public List<string> Images { get; set; } = new();         // Cover photo + gallery URLs
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
