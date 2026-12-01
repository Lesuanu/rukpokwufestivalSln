using Amazon.DynamoDBv2.DataModel;

namespace rukpokwufestivalapi.Domain.Entities;

[DynamoDBTable("Contestants")]
public class Contestant
{
    [DynamoDBHashKey]
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Name { get; set; } = string.Empty;
    public string Initial { get; set; } = string.Empty;
    public int Age { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int Votes { get; set; }
    public string Color { get; set; } = "#8c426d";
    public List<string> Images { get; set; } = new();
    public List<string> Gallery { get; set; } = new();
    public string Category { get; set; } = string.Empty;
    public string? ContestantNumber { get; set; }
    public string? Hometown { get; set; }
    public string? Talent { get; set; }
    public string? Quote { get; set; }
    public string? SocialHandle { get; set; }
    public bool IsFeatured { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
