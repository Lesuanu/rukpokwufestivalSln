using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.DataModel;
using Amazon.DynamoDBv2.Model;
using rukpokwufestivalapi.Domain.Entities;
using rukpokwufestivalapi.Entities;
using System.Net.Http.Headers;
using System.Text.Json;

namespace rukpokwufestivalapi.Features.Pageants.VoteContestant;

public class VoteContestantHandler
{
    private readonly IDynamoDBContext _dbContext;
    private readonly IAmazonDynamoDB _dynamoDb;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _configuration;

    private const long PricePerVoteKobo = 10_000; // ₦100 per vote

    public VoteContestantHandler(
        IDynamoDBContext dbContext,
        IAmazonDynamoDB dynamoDb,
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration)
    {
        _dbContext = dbContext;
        _dynamoDb = dynamoDb;
        _httpClientFactory = httpClientFactory;
        _configuration = configuration;
    }

    public async Task<(bool IsSuccess, int StatusCode, string? ErrorMessage, VoteContestantResponse? Data)> HandleAsync(
        string contestantId,
        VoteContestantRequest request,
        CancellationToken cancellationToken = default)
    {
        // 1. Load the contestant first
        var contestant = await _dbContext.LoadAsync<PageantApplication>(contestantId, cancellationToken);
        if (contestant is null)
        {
            return (false, StatusCodes.Status404NotFound, "Contestant not found.", null);
        }

        // 2. Idempotency check: if webhook or an earlier call already credited this reference, return 200 OK
        var existingTx = await _dbContext.LoadAsync<VoteTransaction>(request.Reference, cancellationToken);
        if (existingTx is not null)
        {
            var alreadyCreditedResponse = new VoteContestantResponse(
                ContestantId: contestant.Id,
                Votes: contestant.Votes,
                VotesAdded: existingTx.VotesAdded,
                Message: $"Your {existingTx.VotesAdded} vote(s) for {contestant.FullName} have already been credited!"
            );
            return (true, StatusCodes.Status200OK, null, alreadyCreditedResponse);
        }

        // 3. Verify transaction directly with Paystack API
        var secretKey = _configuration["Paystack:SecretKey"];
        if (string.IsNullOrWhiteSpace(secretKey))
        {
            return (false, StatusCodes.Status500InternalServerError, "Paystack secret key is not configured.", null);
        }

        var client = _httpClientFactory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", secretKey);

        var verifyRes = await client.GetAsync(
            $"https://api.paystack.co/transaction/verify/{Uri.EscapeDataString(request.Reference)}",
            cancellationToken);

        if (!verifyRes.IsSuccessStatusCode)
        {
            return (false, StatusCodes.Status400BadRequest, "Could not verify payment with Paystack.", null);
        }

        using var doc = JsonDocument.Parse(await verifyRes.Content.ReadAsStringAsync(cancellationToken));
        var data = doc.RootElement.GetProperty("data");

        var status = data.GetProperty("status").GetString();
        var amountKobo = data.GetProperty("amount").GetInt64();
        var currency = data.GetProperty("currency").GetString();
        var voterEmail = data.GetProperty("customer").GetProperty("email").GetString() ?? string.Empty;

        long expectedKobo = request.VoteCount * PricePerVoteKobo;

        if (!string.Equals(status, "success", StringComparison.OrdinalIgnoreCase) ||
            !string.Equals(currency, "NGN", StringComparison.OrdinalIgnoreCase) ||
            amountKobo < expectedKobo)
        {
            return (false, StatusCodes.Status400BadRequest, "Payment verification failed or amount mismatch.", null);
        }

        // 4. Record transaction & atomically increment contestant votes
        await _dbContext.SaveAsync(new VoteTransaction
        {
            Reference = request.Reference,
            ContestantId = contestant.Id,
            VotesAdded = request.VoteCount,
            AmountPaidKobo = amountKobo,
            VoterEmail = voterEmail,
            VerifiedAt = DateTime.UtcNow
        }, cancellationToken);

        var updateRes = await _dynamoDb.UpdateItemAsync(new UpdateItemRequest
        {
            TableName = "PageantApplications",
            Key = new Dictionary<string, AttributeValue>
            {
                ["Id"] = new AttributeValue { S = contestant.Id }
            },
            UpdateExpression = "ADD Votes :inc",
            ExpressionAttributeValues = new Dictionary<string, AttributeValue>
            {
                [":inc"] = new AttributeValue { N = request.VoteCount.ToString() }
            },
            ReturnValues = ReturnValue.UPDATED_NEW
        }, cancellationToken);

        var updatedVotes = int.Parse(updateRes.Attributes["Votes"].N);

        var response = new VoteContestantResponse(
            ContestantId: contestant.Id,
            Votes: updatedVotes,
            VotesAdded: request.VoteCount,
            Message: $"Successfully added {request.VoteCount} vote(s) for {contestant.FullName}!"
        );

        return (true, StatusCodes.Status200OK, null, response);
    }
}
