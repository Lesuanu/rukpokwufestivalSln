using FluentAssertions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using rukpokwufestivalapi.test.Integration;
using rukpokwufestivalapi.test.Shared;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Xunit;
using rukpokwufestivalapi.Features.Pageants.PostApplication;

namespace rukpokwuFestivalApi.test.Integration.Pageants;

public class SubmitPageantEndpointTests : IClassFixture<rukpokwufestivalapi.test.Shared.CustomIntegrationWebApplicationFactory<Program>>
{
    private readonly rukpokwufestivalapi.test.Shared.CustomIntegrationWebApplicationFactory<Program> _factory;

    public SubmitPageantEndpointTests(rukpokwufestivalapi.test.Shared.CustomIntegrationWebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Submit_Application_Returns_Ok_When_User_Is_Performer()
    {
        // Arrange
        var client = _factory.CreateClient();

        // Add a fake token that assigns the "Performer" role
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Test", "Performer");

        var request = new SubmitPageantRequest(
                "Invalid Category",
                "John Doe",
                "test@test.com",
                "1234567890",
                25,
                "This is a valid statement that is long enough.",
                new List<string>(), // Argument 7: Images
                true                // Argument 8: AgreeToTerms
            );
        // Act
        var response = await client.PostAsJsonAsync("/api/pageant", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<SubmitPageantResponse>();
        result.Should().NotBeNull();
        result.Message.Should().Be("Application submitted successfully.");
    }

    [Fact]
    public async Task Submit_Application_Returns_Unauthorized_When_User_Is_Not_Performer()
    {
        // Arrange
        var client = _factory.CreateClient();

        // Add a fake token that assigns the "Attendee" role
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Test", "Attendee");

        var request = new SubmitPageantRequest(
                "Invalid Category",
                "John Doe",
                "test@test.com",
                "1234567890",
                25,
                "This is a valid statement that is long enough.",
                new List<string>(), // Argument 7: Images
                true                // Argument 8: AgreeToTerms
            );

        // Act
        var response = await client.PostAsJsonAsync("/api/pageant", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Submit_Application_Returns_BadRequest_When_Validation_Fails()
    {
        // Arrange
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Test", "Performer");

        // Invalid Request (Age is 15, which is under 18)
        var request = new SubmitPageantRequest(
                "Invalid Category",
                "John Doe",
                "test@test.com",
                "1234567890",
                25,
                "This is a valid statement that is long enough.",
                new List<string>(), // Argument 7: Images
                true                // Argument 8: AgreeToTerms
            );

        // Act
        var response = await client.PostAsJsonAsync("/api/pageant", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }


    public class PageantTests : IClassFixture<CustomIntegrationWebApplicationFactory<Program>>
    {
        private readonly HttpClient _client;

        public PageantTests(CustomIntegrationWebApplicationFactory<Program> factory)
        {
            _client = factory.CreateClient();
        }

        [Fact]
        public async Task GetContestants_ShouldReturnSeededData()
        {
            // Act
            var response = await _client.GetAsync("/api/contestants");
            var content = await response.Content.ReadAsStringAsync();

            // Assert
            Assert.Equal(System.Net.HttpStatusCode.OK, response.StatusCode);
            Assert.Contains("Test Queen", content);
        }
    }
}