using Amazon.DynamoDBv2.DataModel;

namespace rukpokwufestivalapi.Domain.Entities;

[DynamoDBTable("FestivalApp_Events")]
public class FestivalEvent
{
    [DynamoDBHashKey]
    public string Id { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;
    public int Day { get; set; } = 1;
    public string Category { get; set; } = "General"; // e.g., Ceremony, Culture, Music, Pageant
    public string Date { get; set; } = string.Empty;     // e.g., "December 30, 2026"
    public string Time { get; set; } = string.Empty;     // e.g., "7:00 AM"
    public string Venue { get; set; } = string.Empty;    // e.g., "Rukpokwu Civic Centre"
    public string Description { get; set; } = string.Empty;
    public string Image { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public bool IsManualStatus { get; set; } = false;
    public string? EndTime { get; set; }

    // Allowed values: "NotStarted", "InProgress", "Completed"
    public string Status { get; set; } = "NotStarted";
   


    public static string ResolveStatus(FestivalEvent ev)
    {
        if (ev.IsManualStatus && !string.IsNullOrWhiteSpace(ev.Status))
            return ev.Status;

        if (!DateTime.TryParse($"{ev.Date} {ev.Time}", out var startLocal))
            return string.IsNullOrWhiteSpace(ev.Status) ? "NotStarted" : ev.Status;

        var lagosZone = TimeZoneInfo.FindSystemTimeZoneById("Africa/Lagos");
        var nowLagos = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, lagosZone);

        //var endLocal = !string.IsNullOrWhiteSpace(ev.EndTime) &&
        //             DateTime.TryParse($"{ev.Date} {ev.EndTime}", out var parsedEnd)
        //? parsedEnd
        //: startLocal.AddHours(3);
        var endLocal = startLocal.AddHours(3);

        if (nowLagos < startLocal) return "NotStarted";
        if (nowLagos <= endLocal) return "InProgress";
        return "Completed";
    }
}
