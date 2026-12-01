using Amazon.DynamoDBv2.DataModel;
using Microsoft.AspNetCore.Mvc;
using rukpokwufestivalapi.Domain.Entities;

namespace rukpokwufestivalapi.Features.Contestants;

public static class ContestantEndpoints
{
    /*
    public static void MapContestantEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/contestants")
                       .WithTags("Contestants");

        // 1. GET /api/contestants (Public)
        group.MapGet("/", async ([FromServices] IDynamoDBContext dbContext) =>
        {
            var search = dbContext.ScanAsync<Contestant>(new List<ScanCondition>());
            var list = await search.GetRemainingAsync();
            return Results.Ok(list.OrderBy(c => c.ContestantNumber).ThenBy(c => c.CreatedAt));
        })
        .AllowAnonymous()
        .WithName("GetContestants");

        // 2. POST /api/contestants/upload (Upload real image files)
        group.MapPost("/upload", async (
            HttpRequest httpRequest,
            IWebHostEnvironment env) =>
        {
            if (!httpRequest.HasFormContentType || httpRequest.Form.Files.Count == 0)
            {
                return Results.BadRequest(new { message = "No image files were uploaded." });
            }

            var webRoot = env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
            var uploadFolder = Path.Combine(webRoot, "uploads", "contestants");
            Directory.CreateDirectory(uploadFolder);

            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp", ".avif" };
            var uploadedUrls = new List<string>();
            var baseUrl = $"{httpRequest.Scheme}://{httpRequest.Host}";

            foreach (var file in httpRequest.Form.Files)
            {
                var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
                if (!allowedExtensions.Contains(ext))
                {
                    return Results.BadRequest(new { message = $"Unsupported file type: {ext}" });
                }

                var fileName = $"{Guid.NewGuid()}{ext}";
                var filePath = Path.Combine(uploadFolder, fileName);

                await using var stream = new FileStream(filePath, FileMode.Create);
                await file.CopyToAsync(stream);

                uploadedUrls.Add($"{baseUrl}/uploads/contestants/{fileName}");
            }

            return Results.Ok(new { urls = uploadedUrls });
        })
        .DisableAntiforgery()
        .RequireAuthorization(policy => policy.RequireRole("ORGANIZER", "Organizer"))
        .WithName("UploadContestantImages");

        // 3. POST /api/contestants (Create)
        group.MapPost("/", async (
            [FromBody] CreateOrUpdateContestantRequest request,
            [FromServices] IDynamoDBContext dbContext) =>
        {
            var initials = string.Concat(
                request.Name.Trim()
                    .Split(' ', StringSplitOptions.RemoveEmptyEntries)
                    .Select(p => char.ToUpperInvariant(p))
                    .Take(2));

            var contestant = new Contestant
            {
                Id = Guid.NewGuid().ToString(),
                Name = request.Name.Trim(),
                Initial = initials,
                Age = request.Age,
                Title = request.Title.Trim(),
                Category = request.Category,
                Description = request.Description.Trim(),
                Images = request.Images,
                Gallery = request.Images,
                ContestantNumber = request.ContestantNumber?.Trim(),
                Hometown = request.Hometown?.Trim(),
                Talent = request.Talent?.Trim(),
                Quote = request.Quote?.Trim(),
                SocialHandle = request.SocialHandle?.Trim(),
                IsFeatured = request.IsFeatured,
                Votes = 0
            };

            await dbContext.SaveAsync(contestant);
            return Results.Ok(contestant);
        })
        .RequireAuthorization(policy => policy.RequireRole("ORGANIZER", "Organizer"))
        .WithName("CreateContestant");

        // 4. PUT /api/contestants/{id} (Update)
        group.MapPut("/{id}", async (
            [FromRoute] string id,
            [FromBody] CreateOrUpdateContestantRequest request,
            [FromServices] IDynamoDBContext dbContext) =>
        {
            var existing = await dbContext.LoadAsync<Contestant>(id);
            if (existing is null) return Results.NotFound();

            existing.Name = request.Name.Trim();
            existing.Initial = string.Concat(
                request.Name.Trim()
                    .Split(' ', StringSplitOptions.RemoveEmptyEntries)
                    .Select(p => char.ToUpperInvariant(p))
                    .Take(2));
            existing.Age = request.Age;
            existing.Title = request.Title.Trim();
            existing.Category = request.Category;
            existing.Description = request.Description.Trim();
            existing.Images = request.Images;
            existing.Gallery = request.Images;
            existing.ContestantNumber = request.ContestantNumber?.Trim();
            existing.Hometown = request.Hometown?.Trim();
            existing.Talent = request.Talent?.Trim();
            existing.Quote = request.Quote?.Trim();
            existing.SocialHandle = request.SocialHandle?.Trim();
            existing.IsFeatured = request.IsFeatured;

            await dbContext.SaveAsync(existing);
            return Results.Ok(existing);
        })
        .RequireAuthorization(policy => policy.RequireRole("ORGANIZER", "Organizer"))
        .WithName("UpdateContestant");

        // 5. DELETE /api/contestants/{id} (Delete)
        group.MapDelete("/{id}", async (
            [FromRoute] string id,
            [FromServices] IDynamoDBContext dbContext) =>
        {
            var existing = await dbContext.LoadAsync<Contestant>(id);
            if (existing is null) return Results.NotFound();

            await dbContext.DeleteAsync(existing);
            return Results.NoContent();
        })
        .RequireAuthorization(policy => policy.RequireRole("ORGANIZER", "Organizer"))
        .WithName("DeleteContestant");

        // 6. POST /api/contestants/{id}/vote (Vote)
        group.MapPost("/{id}/vote", async (
            [FromRoute] string id,
            [FromServices] IDynamoDBContext dbContext) =>
        {
            var existing = await dbContext.LoadAsync<Contestant>(id);
            if (existing is null) return Results.NotFound();

            existing.Votes += 1;
            await dbContext.SaveAsync(existing);
            return Results.Ok(existing);
        })
        .AllowAnonymous()
        .WithName("VoteContestant");
    }
    */
}
