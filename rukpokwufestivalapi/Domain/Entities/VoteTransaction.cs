using Amazon.DynamoDBv2.DataModel;

namespace rukpokwufestivalapi.Entities;

[DynamoDBTable("VoteTransactions")]
public class VoteTransaction
{
    [DynamoDBHashKey]
    public string Reference { get; set; } = string.Empty;

    public string ContestantId { get; set; } = string.Empty;
    public int VotesAdded { get; set; }
    public long AmountPaidKobo { get; set; }
    public string VoterEmail { get; set; } = string.Empty;
    public DateTime VerifiedAt { get; set; } = DateTime.UtcNow;
}
