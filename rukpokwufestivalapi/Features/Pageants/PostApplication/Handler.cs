using Amazon.DynamoDBv2.DataModel;
using Amazon.DynamoDBv2.DocumentModel;
using Microsoft.EntityFrameworkCore;
using rukpokwufestivalapi.Domain.Entities;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace rukpokwufestivalapi.Features.Pageants.PostApplication;

public class DuplicateApplicationException : Exception
{
    public string ApplicationId { get; }
    public string Status { get; }

    public DuplicateApplicationException(string applicationId, string status)
        : base("You have already submitted a pageant application.")
    {
        ApplicationId = applicationId;
        Status = status;
    }
}

public class SubmitPageantHandler
{
    private readonly IDynamoDBContext _dbContext;

    public SubmitPageantHandler(IDynamoDBContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<SubmitPageantResponse> HandleAsync(SubmitPageantRequest request, ClaimsPrincipal user)
    {
        // 1. Get the User ID from the JWT Token
        var userId = user.FindFirstValue(ClaimTypes.NameIdentifier)
                     ?? user.FindFirstValue(JwtRegisteredClaimNames.Sub);
        if (string.IsNullOrEmpty(userId))
        {
            throw new UnauthorizedAccessException("User is not authenticated.");
        }

        // 2. Check DynamoDB for an existing active application by UserId
        var conditions = new List<ScanCondition>
        {
            new ScanCondition(nameof(PageantApplication.UserId), ScanOperator.Equal, userId)
        };

        var existingApps = await _dbContext
            .ScanAsync<PageantApplication>(conditions)
            .GetRemainingAsync();

        var existing = existingApps.FirstOrDefault(a =>
            !string.Equals(a.Status, "Rejected", StringComparison.OrdinalIgnoreCase));


        if (existing is not null)
        {
            throw new DuplicateApplicationException(existing.Id, existing.Status ?? "Pending");
        }

        var maxNumber = existingApps
            .Select(a => a.ContestantNumber)
            .Where(num => !string.IsNullOrWhiteSpace(num))
            .Select(num =>
            {
                var digits = new string(num!.Where(char.IsDigit).ToArray());
                return int.TryParse(digits, out var n) ? n : 0;
            })
            .DefaultIfEmpty(0)
            .Max();

        var nextContestantNumber = $"RUF-{(maxNumber + 1):D3}";

        var application = new PageantApplication
        {
            Id = Guid.NewGuid().ToString(),
            UserId = userId,
            Category = request.Category,
            FullName = request.FullName,
            Email = request.Email,
            Phone = request.Phone,
            Age = request.Age,
            Statement = request.Statement,
            Images = request.Images ?? new List<string>(), 
            SubmittedAt = DateTime.UtcNow
        };

        // 3. Save to DynamoDB
        await _dbContext.SaveAsync(application);

        // 4. Return Response
        return new SubmitPageantResponse(application.Id, "Application submitted successfully.");
    }
}