using Amazon.DynamoDBv2.DataModel;

[DynamoDBTable("FestivalApp_OrganizerRequests")]
public class OrganizerRequest
{
    [DynamoDBHashKey]
    public string Id { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty; // e.g. "Pageant Committee", "Logistics", "Media & PR"
    public string Reason { get; set; } = string.Empty;
    public string Status { get; set; } = "Pending"; // Pending, Approved, Rejected
    public DateTime RequestedAt { get; set; } = DateTime.UtcNow;
}