using Amazon.DynamoDBv2.DataModel;
using Amazon.S3;
using Amazon.S3.Model;
using FluentValidation;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using rukpokwufestivalapi.Domain.Entities;
using rukpokwufestivalapi.Features.FestivalEvents.CreateFestivalEvent;
using rukpokwufestivalapi.Features.FestivalEvents.DeleteFestivalEvent;
using rukpokwufestivalapi.Features.FestivalEvents.GetFestivalEvent;
using rukpokwufestivalapi.Features.FestivalEvents.UpdateFestivalEvent;

namespace rukpokwufestivalapi.Features.FestivalEvents;


public static class FestivalEventEndpoints
{
    public static void MapEventEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/events");

        // 1. GET /api/events (Public list for Events page)
        group.MapGet("/", async (
            [FromServices] GetFestivalEventHandlers handler,
            CancellationToken ct) =>
        {
            var events = await handler.GetAllAsync(ct);
            return Results.Ok(events);
        })
        .AllowAnonymous()
        .WithName("GetAllEvents");

        // 2. GET /api/events/{id} (Public single event details page)
        group.MapGet("/{id}", async (
            [FromRoute] string id,
            [FromServices] GetFestivalEventHandlers handler,
            CancellationToken ct) =>
        {
            var evt = await handler.GetByIdAsync(id, ct);
            return evt is null
                ? Results.NotFound(new { message = "Event not found." })
                : Results.Ok(evt);
        })
        .AllowAnonymous()
        .WithName("GetEventById");

        // 3. POST /api/events/upload (Organizer uploads event banner image to S3 / local)
        group.MapPost("/upload", async (
            HttpRequest httpRequest,
            [FromServices] IAmazonS3 s3Client,
            IWebHostEnvironment env,
            IConfiguration config) =>
        {
            if (!httpRequest.HasFormContentType || httpRequest.Form.Files.Count == 0)
                return Results.BadRequest(new { message = "No image uploaded." });

            var file = httpRequest.Form.Files[0];
            if (file.Length > 5 * 1024 * 1024)
                return Results.BadRequest(new { message = "Image exceeds 5MB maximum limit." });

            var allowed = new[] { ".jpg", ".jpeg", ".png", ".webp", ".avif" };
            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!allowed.Contains(ext))
                return Results.BadRequest(new { message = $"Unsupported file type: {ext}" });

            var fileName = $"{Guid.NewGuid()}{ext}";
            string url;

            if (env.IsDevelopment())
            {
                var webRoot = env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
                var folder = Path.Combine(webRoot, "uploads", "events");
                Directory.CreateDirectory(folder);

                await using var fs = new FileStream(Path.Combine(folder, fileName), FileMode.Create);
                await file.CopyToAsync(fs);
                url = $"{httpRequest.Scheme}://{httpRequest.Host}/uploads/events/{fileName}";
            }
            else
            {
                var bucketName = config["AWS:S3BucketName"] ?? "rukpokwu-festival-uploads";
                var cloudFrontDomain = config["AWS:CloudFrontDomain"] ?? "https://cloudfront.net";
                var key = $"events/{fileName}";

                await using var stream = file.OpenReadStream();
                await s3Client.PutObjectAsync(new PutObjectRequest
                {
                    BucketName = bucketName,
                    Key = key,
                    InputStream = stream,
                    ContentType = file.ContentType,
                    Headers = { CacheControl = "public, max-age=31536000, immutable" }
                });

                url = $"{cloudFrontDomain.TrimEnd('/')}/{key}";
            }

            return Results.Ok(new { url });
        })
        .DisableAntiforgery()
        .RequireAuthorization(policy => policy.RequireRole("Organizer", "ORGANIZER"))
        .WithName("UploadEventImage");

        // 4. POST /api/events (Organizer creates event)
        group.MapPost("/", async (
            [FromBody] CreateEventRequest request,
            [FromServices] IValidator<CreateEventRequest> validator,
            [FromServices] CreateFestivalEventHandlers handler,
            CancellationToken ct) =>
        {
            var validation = await validator.ValidateAsync(request, ct);
            if (!validation.IsValid)
                return Results.ValidationProblem(validation.ToDictionary());

            var result = await handler.CreateAsync(request, ct);
            return Results.Created($"/api/events/{result.Event!.Id}", result);
        })
        .RequireAuthorization(policy => policy.RequireRole("Organizer", "ORGANIZER"))
        .WithName("CreateEvent");

        // 5. PUT /api/events/{id} (Organizer updates event)
        group.MapPut("/{id}", async (
            [FromRoute] string id,
            [FromBody] UpdateEventRequest request,
            [FromServices] IValidator<UpdateEventRequest> validator,
            [FromServices] UpdateFestivalEventHandlers handler,
            CancellationToken ct) =>
        {
            var validation = await validator.ValidateAsync(request, ct);
            if (!validation.IsValid)
                return Results.ValidationProblem(validation.ToDictionary());

            var result = await handler.UpdateAsync(id, request, ct);
            return result is null
                ? Results.NotFound(new { message = "Event not found." })
                : Results.Ok(result);
        })
        .RequireAuthorization(policy => policy.RequireRole("Organizer", "ORGANIZER"))
        .WithName("UpdateEvent");

        // 6. DELETE /api/events/{id} (Organizer deletes event)
        group.MapDelete("/{id}", async (
            [FromRoute] string id,
            [FromServices] DeleteFestivalEventHandlers handler,
            CancellationToken ct) =>
        {
            var result = await handler.DeleteAsync(id, ct);
            return result is null
                ? Results.NotFound(new { message = "Event not found." })
                : Results.Ok(result);
        })
        .RequireAuthorization(policy => policy.RequireRole("Organizer", "ORGANIZER"))
        .WithName("DeleteEvent");

        // POST /api/events/seed (Organizer imports default festival schedule into DynamoDB)
        group.MapPost("/seed", async (
            [FromBody] List<CreateEventRequest> defaults,
            [FromServices] SeedEventHandler handler,
            CancellationToken ct) =>
        {
            if (defaults is null || defaults.Count == 0)
                return Results.BadRequest(new { message = "No default events provided." });

            var result = await handler.SeedAsync(defaults, ct);
            return Results.Ok(result);
        })
        .RequireAuthorization(policy => policy.RequireRole("Organizer", "ORGANIZER"))
        .WithName("SeedDefaultEvents");

    }
}
