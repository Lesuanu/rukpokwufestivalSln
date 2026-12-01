using Amazon.DynamoDBv2.DataModel;

namespace rukpokwufestivalapi.Features.Shared.Dto;

// Shared DynamoDB item shape. Reuse this in CreateFestival too.
// Table: FestivalEvents, partition key: Id (Number)
[DynamoDBTable("FestivalEvents")]
public class FestivalEventEntity
{
    [DynamoDBHashKey("Id")]
    public int Id { get; set; }

    public int Day { get; set; }
    public string Title { get; set; } = default!;
    public string Category { get; set; } = default!;
    public string Date { get; set; } = default!;
    public string Time { get; set; } = default!;
    public string Location { get; set; } = default!;
    public string Description { get; set; } = default!;
    public string Image { get; set; } = default!;
    public string? LongDescription { get; set; }
    public List<string>? Highlights { get; set; }
}
