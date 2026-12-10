using Amazon.DynamoDBv2.DataModel;
using Application.Organizer.Responses;
using rukpokwufestivalapi.Domain.Entities;

public class DeleteApplicationHandler
{
    private readonly IDynamoDBContext _dbContext;

    public DeleteApplicationHandler(IDynamoDBContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<OrganizerActionResponse?> HandleAsync(string id)
    {
        var appItem = await _dbContext.LoadAsync<PageantApplication>(id);
        if (appItem is null) return null;

        await _dbContext.DeleteAsync(appItem);
        return new OrganizerActionResponse($"Deleted {appItem.FullName}'s application.");
    }
}