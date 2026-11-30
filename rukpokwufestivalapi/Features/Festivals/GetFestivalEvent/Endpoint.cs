using FluentValidation.Results;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace rukpokwufestivalapi.Features.Festivals.GetFestivalEvent
{
    public static class GetFestivalEventEndpoint
    {
        public static void MapGetFestivalEvent(this IEndpointRouteBuilder app)
        {
            app.MapGet("/festivals/events/{id:long}", async (HttpContext httpContext, long id) =>
            {
                var request = new GetFestivalEventRequest { Id = id };

                var validator = httpContext.RequestServices.GetService<GetFestivalEventValidator>() ?? new GetFestivalEventValidator();
                ValidationResult validation = validator.Validate(request);
                if (!validation.IsValid)
                {
                    return Results.BadRequest(validation.Errors.Select(e => new { e.PropertyName, e.ErrorMessage }));
                }

                var handler = httpContext.RequestServices.GetService<GetFestivalEventHandler>() ?? new GetFestivalEventHandler(httpContext.RequestServices.GetRequiredService<Amazon.DynamoDBv2.DataModel.IDynamoDBContext>());

                var result = await handler.HandleAsync(request);
                if (result == null)
                    return Results.NotFound();

                return Results.Ok(result);
            })
            .WithName("GetFestivalEvent")
            .WithTags("Festivals");
        }
    }
}
