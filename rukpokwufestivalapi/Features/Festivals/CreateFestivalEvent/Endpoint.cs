using FluentValidation.Results;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace rukpokwufestivalapi.Features.Festivals.CreateFestivalEvent
{
    public static class CreateFestivalEventEndpoint
    {
        public static void MapCreateFestivalEvent(this IEndpointRouteBuilder app)
        {
            app.MapPost("/festivals/events", async (HttpContext httpContext) =>
            {
                var request = await httpContext.Request.ReadFromJsonAsync<CreateFestivalEventRequest>();
                if (request == null)
                    return Results.BadRequest("Invalid request payload");

                // Resolve validator and handler from DI
                var validator = httpContext.RequestServices.GetService<CreateFestivalEventValidator>() ?? new CreateFestivalEventValidator();
                ValidationResult validation = validator.Validate(request);
                if (!validation.IsValid)
                {
                    return Results.BadRequest(validation.Errors.Select(e => new { e.PropertyName, e.ErrorMessage }));
                }

                // Resolve IDynamoDBContext from DI
                var context = httpContext.RequestServices.GetService<Amazon.DynamoDBv2.DataModel.IDynamoDBContext>();
                if (context == null)
                    return Results.Problem("DynamoDB context is not available");

                var handler = httpContext.RequestServices.GetService<CreateFestivalEventHandler>() ?? new CreateFestivalEventHandler(context);
                var result = await handler.HandleAsync(request);

                if (result.Success)
                    return Results.Created($"/festivals/events/{result.Id}", result);

                return Results.Problem(result.Message);
            })
            .Accepts<CreateFestivalEventRequest>("application/json")
            .Produces(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .WithName("CreateFestivalEvent")
            .WithTags("Festivals");
        }
    }
}
