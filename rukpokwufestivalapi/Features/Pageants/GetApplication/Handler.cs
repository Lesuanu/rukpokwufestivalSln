using Amazon.DynamoDBv2.DataModel;
using Amazon.DynamoDBv2.DocumentModel;
using rukpokwufestivalapi.Domain.Entities;
using System.Security.Claims;

namespace rukpokwufestivalapi.Features.Pageants.GetApplications;

public class GetPageantApplicationsHandler
{
    private readonly IDynamoDBContext _dbContext;

    public GetPageantApplicationsHandler(IDynamoDBContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<List<GetPageantApplicationResponse>> HandleAsync(ClaimsPrincipal user)
    {
        var userId = user.FindFirstValue(ClaimTypes.NameIdentifier)
                     ?? user.FindFirstValue("sub");

        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new UnauthorizedAccessException("User ID claim not found in token.");
        }

        // Query the UserId-Index GSI we created earlier
        var queryConfig = new QueryOperationConfig
        {
            IndexName = "UserId-Index"
        };

        var search = _dbContext.QueryAsync<PageantApplication>(
            userId,
            new QueryConfig { IndexName = "UserId-Index" });

        var applications = await search.GetRemainingAsync();

        return applications
            .OrderByDescending(a => a.SubmittedAt)
            .Select(a => new GetPageantApplicationResponse(
                a.Id,
                a.UserId,
                a.Category,
                a.FullName,
                a.Email,
                a.Phone,
                a.Age,
                a.Statement,
                a.SubmittedAt,
                a.Images))
            .ToList();
    }
}
