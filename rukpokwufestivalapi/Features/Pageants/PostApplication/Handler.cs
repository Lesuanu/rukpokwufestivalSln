using System.Security.Claims;
using Amazon.DynamoDBv2.DataModel;
using rukpokwufestivalapi.Domain.Entities;

namespace rukpokwufestivalapi.Features.Pageants.PostApplication;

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
        var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            throw new UnauthorizedAccessException("User is not authenticated.");
        }

        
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