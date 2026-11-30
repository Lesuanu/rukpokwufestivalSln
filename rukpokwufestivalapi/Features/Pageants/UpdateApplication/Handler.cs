using System.Security.Claims;
using Amazon.DynamoDBv2.DataModel;
using rukpokwufestivalapi.Domain.Entities;

namespace rukpokwufestivalapi.Features.Pageants.UpdateApplication;

public class UpdatePageantApplicationHandler
{
    private readonly IDynamoDBContext _dbContext;

    public UpdatePageantApplicationHandler(IDynamoDBContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<UpdatePageantApplicationResponse> HandleAsync(
        string id,
        UpdatePageantApplicationRequest request,
        ClaimsPrincipal user)
    {
        var userId = user.FindFirstValue(ClaimTypes.NameIdentifier)
                     ?? user.FindFirstValue("sub");

        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new UnauthorizedAccessException("User ID claim not found in token.");
        }

        // 1. Load the existing application by Partition Key (Id)
        var existing = await _dbContext.LoadAsync<PageantApplication>(id);

        if (existing is null)
        {
            throw new KeyNotFoundException($"Pageant application '{id}' was not found.");
        }

        // 2. Ensure the logged-in user owns this application
        if (!string.Equals(existing.UserId, userId, StringComparison.Ordinal))
        {
            throw new UnauthorizedAccessException("You do not have permission to update this application.");
        }

        // 3. Update editable properties (preserve Id, UserId, and SubmittedAt)
        existing.Category = request.Category;
        existing.FullName = request.FullName;
        existing.Email = request.Email;
        existing.Phone = request.Phone;
        existing.Age = request.Age;
        existing.Statement = request.Statement;
        existing.Images = request.Images ?? existing.Images;
        existing.Hometown = request.Hometown?.Trim();
        existing.Talent = request.Talent?.Trim();
        existing.Quote = request.Quote?.Trim();
        existing.SocialHandle = request.SocialHandle?.Trim();

        await _dbContext.SaveAsync(existing);

        return new UpdatePageantApplicationResponse(
            existing.Id,
            existing.UserId,
            existing.Category,
            existing.FullName,
            existing.Email,
            existing.Phone,
            existing.Age,
            existing.Statement,
            existing.SubmittedAt,
            existing.Images
        );
    }
}
