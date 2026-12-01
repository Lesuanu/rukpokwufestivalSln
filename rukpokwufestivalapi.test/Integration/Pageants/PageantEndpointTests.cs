using System.Net;
using System.Net.Http.Json;
using rukpokwufestivalapi.Domain.Entities;
using rukpokwufestivalapi.Features.Pageants.GetApplications;
using rukpokwufestivalapi.Features.Pageants.UpdateApplication;
using rukpokwufestivalapi.test.Shared;
using Xunit;

namespace rukpokwufestivalapi.test.Features.Pageants;

public class PageantEndpointsTests : IClassFixture<CustomIntegrationWebApplicationFactory<Program>>
{
    private readonly CustomIntegrationWebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

    public PageantEndpointsTests(CustomIntegrationWebApplicationFactory<Program> factory)
    {
        _factory = factory;
        _factory.PageantStore.Clear();
        _client = factory.CreateClient();
    }

    private void AuthenticateAs(string userId, string role)
    {
        _client.DefaultRequestHeaders.Remove(TestAuthHandler.UserIdHeader);
        _client.DefaultRequestHeaders.Remove(TestAuthHandler.RoleHeader);
        _client.DefaultRequestHeaders.Add(TestAuthHandler.UserIdHeader, userId);
        _client.DefaultRequestHeaders.Add(TestAuthHandler.RoleHeader, role);
    }

    [Fact]
    public async Task GetMyApplications_ReturnsOnlyLoggedInUsersItems()
    {
        _factory.PageantStore.AddRange(new[]
        {
            new PageantApplication { Id = "app-1", UserId = "user-1", FullName = "Amanda", Category = "Miss Rukpokwu" },
            new PageantApplication { Id = "app-2", UserId = "user-2", FullName = "Chinedu", Category = "Mr Rukpokwu" }
        });

        AuthenticateAs("user-1", "PERFORMER");

        var response = await _client.GetAsync("/api/pageant");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var items = await response.Content.ReadFromJsonAsync<List<GetPageantApplicationResponse>>();
        Assert.NotNull(items);
        Assert.Single(items);
        Assert.Equal("app-1", items[0].Id);
    }

    [Fact]
    public async Task GetAllApplications_AsOrganizer_ReturnsAllItems()
    {
        _factory.PageantStore.AddRange(new[]
        {
            new PageantApplication { Id = "app-1", UserId = "user-1", FullName = "Amanda" },
            new PageantApplication { Id = "app-2", UserId = "user-2", FullName = "Chinedu" }
        });

        AuthenticateAs("org-1", "ORGANIZER");

        var response = await _client.GetAsync("/api/pageant/all");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var items = await response.Content.ReadFromJsonAsync<List<GetPageantApplicationResponse>>();
        Assert.Equal(2, items!.Count);
    }

    [Fact]
    public async Task GetAllApplications_AsPerformer_ReturnsForbidden()
    {
        AuthenticateAs("user-1", "PERFORMER");

        var response = await _client.GetAsync("/api/pageant/all");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task UpdateApplication_WhenOwner_UpdatesAndReturnsOk()
    {
        _factory.PageantStore.Add(new PageantApplication
        {
            Id = "app-1",
            UserId = "user-1",
            Category = "Miss Rukpokwu",
            FullName = "Old Name",
            Email = "amanda@example.com",
            Phone = "+2348012345678",
            Age = 22,
            Statement = "Representing Rukpokwu community with pride and passion."
        });

        AuthenticateAs("user-1", "PERFORMER");

        var updateRequest = new UpdatePageantApplicationRequest(
            "Miss Rukpokwu",
            "Amanda Updated",
            "amanda@example.com",
            "+2348012345678",
            23,
            "Updated statement with more than thirty characters required.",
            new List<string>(), null, null, null, null
        );

        var response = await _client.PutAsJsonAsync("/api/pageant/app-1", updateRequest);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Amanda Updated", _factory.PageantStore.Single().FullName);
    }

    [Fact]
    public async Task UpdateApplication_WhenNotOwner_ReturnsForbidden()
    {
        _factory.PageantStore.Add(new PageantApplication { Id = "app-1", UserId = "user-1" });

        AuthenticateAs("user-2", "PERFORMER");

        var updateRequest = new UpdatePageantApplicationRequest(
            "Miss Rukpokwu",
            "Hacker Name",
            "hacker@example.com",
            "+2348012345678",
            23,
            "Trying to edit someone else's pageant application record.",
            new List<string>(), null, null, null, null
        );

        var response = await _client.PutAsJsonAsync("/api/pageant/app-1", updateRequest);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task DeleteApplication_WhenOwner_ReturnsNoContentAndRemovesItem()
    {
        _factory.PageantStore.Add(new PageantApplication { Id = "app-1", UserId = "user-1" });

        AuthenticateAs("user-1", "PERFORMER");

        var response = await _client.DeleteAsync("/api/pageant/app-1");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Empty(_factory.PageantStore);
    }

    [Fact]
    public async Task DeleteApplication_WhenNotFound_ReturnsNotFound()
    {
        AuthenticateAs("user-1", "PERFORMER");

        var response = await _client.DeleteAsync("/api/pageant/non-existent-id");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
