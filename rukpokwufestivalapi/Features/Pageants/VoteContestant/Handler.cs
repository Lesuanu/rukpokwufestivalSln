using Amazon.DynamoDBv2.DataModel;
using rukpokwufestivalapi.Domain.Entities;
using rukpokwufestivalapi.Entities;
using System.Net.Http.Headers;
using System.Text.Json;

namespace rukpokwufestivalapi.Features.Pageants.VoteContestant;

public class VoteContestantHandler
{
    private readonly IDynamoDBContext _dbContext;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _configuration;

    private const long PricePerVoteKobo = 10_000; // ₦100 per vote

    public VoteContestantHandler(
        IDynamoDBContext dbContext,
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration)
    {
        _dbContext = dbContext;
        _httpClientFactory = httpClientFactory;
        _configuration = configuration;
    }

    public async Task<(bool IsSuccess, int StatusCode, string? ErrorMessage, VoteContestantResponse? Data)> HandleAsync(
        string contestantId,
        VoteContestantRequest request,
        CancellationToken cancellationToken = default)
    {
        // 1. Prevent replay/duplicate use of the same Paystack reference
        var existingTx = await _dbContext.LoadAsync<VoteTransaction>(request.Reference, cancellationToken);
        if (existingTx is not null)
        {
            return (false, StatusCodes.Status409Conflict, "This payment reference has already been credited.", null);
        }

        // 2. Load the contestant
        var contestant = await _dbContext.LoadAsync<PageantApplication>(contestantId, cancellationToken);
        if (contestant is null)
        {
            return (false, StatusCodes.Status404NotFound, "Contestant not found.", null);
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

        // 4. Record transaction & increment contestant votes
        await _dbContext.SaveAsync(new VoteTransaction
        {
            Reference = request.Reference,
            ContestantId = contestant.Id,
            VotesAdded = request.VoteCount,
            AmountPaidKobo = amountKobo,
            VoterEmail = voterEmail,
            VerifiedAt = DateTime.UtcNow
        }, cancellationToken);

        contestant.Votes += request.VoteCount;
        await _dbContext.SaveAsync(contestant, cancellationToken);

        var response = new VoteContestantResponse(
            ContestantId: contestant.Id,
            Votes: contestant.Votes,
            VotesAdded: request.VoteCount,
            Message: $"Successfully added {request.VoteCount} vote(s) for {contestant.FullName}!"
        );

        return (true, StatusCodes.Status200OK, null, response);
    }
}
