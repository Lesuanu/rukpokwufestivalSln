using System.Security.Claims;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace rukpokwufestivalapi.Features.Pageants.PostApplication;

public static class SubmitPageantEndpoint
{
    public static void MapSubmitPageantEndpoint(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/pageant", async (
            [FromBody] SubmitPageantRequest request,
            IValidator<SubmitPageantRequest> validator,
            SubmitPageantHandler handler,
            ClaimsPrincipal user) =>
        {
            // 1. Validate the Request
            var validationResult = await validator.ValidateAsync(request);
            if (!validationResult.IsValid)
            {
                return Results.ValidationProblem(validationResult.ToDictionary());
            }

            // 2. Execute the Handler
            try
            {
                var response = await handler.HandleAsync(request, user);
                return Results.Ok(response);
            }
            catch (UnauthorizedAccessException ex)
            {
                return Results.Unauthorized();
            }
            catch (Exception ex)
            {
                return Results.Problem("An error occurred while saving the application.");
            }
        })
        //.RequireAuthorization(policy => policy.RequireRole("Performer")) // <--- ONLY Performers can hit this
        .RequireAuthorization()
        .WithName("SubmitPageantApplication")
        .WithTags("Pageants");
    }
}