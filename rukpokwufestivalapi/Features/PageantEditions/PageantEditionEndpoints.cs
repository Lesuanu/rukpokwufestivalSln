using FluentValidation;
using Microsoft.AspNetCore.Mvc;

namespace rukpokwufestivalapi.Features.PageantEditions;

public static class PageantEditionEndpoints
{
    public static void MapPageantEditionEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/pageant-editions")
                       .WithTags("Pageant Editions");

        // 1. GET /api/pageant-editions
        group.MapGet("/", async ([FromServices] PageantEditionHandler handler) =>
        {
            var items = await handler.GetAllAsync();
            return Results.Ok(items);
        })
        .AllowAnonymous()
        .WithName("GetAllPageantEditions");

        // 2. GET /api/pageant-editions/{id}
        group.MapGet("/{id}", async (
            [FromRoute] string id,
            [FromServices] PageantEditionHandler handler) =>
        {
            var item = await handler.GetByIdAsync(id);
            return item is null ? Results.NotFound() : Results.Ok(item);
        })
        .AllowAnonymous()
        .WithName("GetPageantEditionById");

        // 3. POST /api/pageant-editions/upload
        group.MapPost("/upload", async (HttpRequest httpRequest, IWebHostEnvironment env) =>
        {
            if (!httpRequest.HasFormContentType || httpRequest.Form.Files.Count == 0)
                return Results.BadRequest(new { message = "No files uploaded." });

            var webRoot = env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
            var uploadFolder = Path.Combine(webRoot, "uploads", "pageants");
            Directory.CreateDirectory(uploadFolder);

            var allowed = new[] { ".jpg", ".jpeg", ".png", ".webp", ".avif" };
            var urls = new List<string>();
            var baseUrl = $"{httpRequest.Scheme}://{httpRequest.Host}";

            foreach (var file in httpRequest.Form.Files)
            {
                var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
                if (!allowed.Contains(ext))
                    return Results.BadRequest(new { message = $"Unsupported file type: {ext}" });

                var fileName = $"{Guid.NewGuid()}{ext}";
                await using var stream = new FileStream(Path.Combine(uploadFolder, fileName), FileMode.Create);
                await file.CopyToAsync(stream);
                urls.Add($"{baseUrl}/uploads/pageants/{fileName}");
            }

            return Results.Ok(new { urls });
        })
        .DisableAntiforgery()
        .RequireAuthorization(policy => policy.RequireRole("ORGANIZER", "Organizer"))
        .WithName("UploadPageantEditionImages");

        // 4. POST /api/pageant-editions
        group.MapPost("/", async (
            [FromBody] SavePageantEditionRequest request,
            [FromServices] IValidator<SavePageantEditionRequest> validator,
            [FromServices] PageantEditionHandler handler) =>
        {
            var validation = await validator.ValidateAsync(request);
            if (!validation.IsValid)
                return Results.ValidationProblem(validation.ToDictionary());

            var created = await handler.CreateAsync(request);
            return Results.Ok(created);
        })
        .RequireAuthorization(policy => policy.RequireRole("ORGANIZER", "Organizer"))
        .WithName("CreatePageantEdition");

        // 5. PUT /api/pageant-editions/{id}
        group.MapPut("/{id}", async (
            [FromRoute] string id,
            [FromBody] SavePageantEditionRequest request,
            [FromServices] IValidator<SavePageantEditionRequest> validator,
            [FromServices] PageantEditionHandler handler) =>
        {
            var validation = await validator.ValidateAsync(request);
            if (!validation.IsValid)
                return Results.ValidationProblem(validation.ToDictionary());

            var updated = await handler.UpdateAsync(id, request);
            return updated is null ? Results.NotFound() : Results.Ok(updated);
        })
        .RequireAuthorization(policy => policy.RequireRole("ORGANIZER", "Organizer"))
        .WithName("UpdatePageantEdition");

        // 6. DELETE /api/pageant-editions/{id}
        group.MapDelete("/{id}", async (
            [FromRoute] string id,
            [FromServices] PageantEditionHandler handler) =>
        {
            var deleted = await handler.DeleteAsync(id);
            return deleted ? Results.NoContent() : Results.NotFound();
        })
        .RequireAuthorization(policy => policy.RequireRole("ORGANIZER", "Organizer"))
        .WithName("DeletePageantEdition");
    }
}
