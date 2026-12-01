using System.Security.Claims;
using Amazon.DynamoDBv2.DataModel;
using rukpokwufestivalapi.Domain.Entities;

namespace rukpokwufestivalapi.Features.Pageants.DeleteApplication;

public class DeletePageantApplicationHandler
{
    private readonly IDynamoDBContext _dbContext;

    public DeletePageantApplicationHandler(IDynamoDBContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task HandleAsync(string id, ClaimsPrincipal user)
    {
        var userId = user.FindFirstValue(ClaimTypes.NameIdentifier)
                     ?? user.FindFirstValue("sub");

        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new UnauthorizedAccessException("User ID claim not found in token.");
        }

        // 1. Load the existing application to verify it exists and check ownership
        var existing = await _dbContext.LoadAsync<PageantApplication>(id);

        if (existing is null)
        {
            throw new KeyNotFoundException($"Pageant application '{id}' was not found.");
        }

        // 2. Ensure the logged-in user owns this application
        if (!string.Equals(existing.UserId, userId, StringComparison.Ordinal))
        {
            throw new UnauthorizedAccessException("You do not have permission to delete this application.");
        }

        // 3. Delete the item from DynamoDB
        await _dbContext.DeleteAsync(existing);
    }
}
