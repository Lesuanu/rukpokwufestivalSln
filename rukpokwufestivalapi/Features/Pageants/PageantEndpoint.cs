using Amazon.DynamoDBv2.DataModel;
using Amazon.S3;
using Amazon.S3.Model;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using rukpokwufestivalapi.Domain.Entities;
using rukpokwufestivalapi.Features.Pageants.DeleteApplication;
using rukpokwufestivalapi.Features.Pageants.GetApplications;
using rukpokwufestivalapi.Features.Pageants.PostApplication;
using rukpokwufestivalapi.Features.Pageants.UpdateApplication;
using rukpokwufestivalapi.Features.Pageants.VoteContestant;
using System.Security.Claims;

namespace rukpokwufestivalapi.Features.Pageants;

public static class PageantEndpoints
{
    public static void MapPageantEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/pageant")
                       .WithTags("Pageants");

        group.MapGet("/all", async (
            [FromServices] IDynamoDBContext dbContext) =>
        {
            try
            {
                var search = dbContext.ScanAsync<PageantApplication>(new List<ScanCondition>());
                var allApplications = await search.GetRemainingAsync();

                var response = allApplications
                    .OrderByDescending(a => a.SubmittedAt)
                    .Select(a => new GetPageantApplicationResponse(
                        a.Id,
                        a.UserId,
                        a.Category,
                        a.FullName,
                        a.Email,
                        a.Phone,
                        a.Age,
                        a.Statement,
                        a.SubmittedAt,
                        a.Images))
                    .ToList();

                return Results.Ok(response);
            }
            catch (Exception)
            {
                return Results.Problem("An error occurred while retrieving all pageant applications.");
            }
        })
            .RequireAuthorization(policy => policy.RequireRole("Organizer", "ORGANIZER"))
            .WithName("GetAllPageantApplications");


        // 1. POST /api/pageant (Submit Application)
        group.MapPost("/", async (
            [FromBody] SubmitPageantRequest request,
            [FromServices] IValidator<SubmitPageantRequest> validator,
            [FromServices] SubmitPageantHandler handler,
            ClaimsPrincipal user) =>
        {
            var validationResult = await validator.ValidateAsync(request);
            if (!validationResult.IsValid)
            {
                return Results.ValidationProblem(validationResult.ToDictionary());
            }

            try
            {
                var response = await handler.HandleAsync(request, user);
                return Results.Ok(response);
            }
            catch (UnauthorizedAccessException)
            {
                return Results.Unauthorized();
            }
            catch (Exception)
            {
                return Results.Problem("An error occurred while saving the application.");
            }
        })
        .RequireAuthorization(policy => policy.RequireRole("Performer", "PERFORMER"))
        .WithName("SubmitPageantApplication");

        // 2. GET /api/pageant (Get Logged-in User's Applications)
        group.MapGet("/", async (
            [FromServices] GetPageantApplicationsHandler handler,
            ClaimsPrincipal user) =>
        {
            try
            {
                var applications = await handler.HandleAsync(user);
                return Results.Ok(applications);
            }
            catch (UnauthorizedAccessException)
            {
                return Results.Unauthorized();
            }
            catch (Exception)
            {
                return Results.Problem("An error occurred while retrieving applications.");
            }
        })
        .RequireAuthorization()
        .WithName("GetMyPageantApplications");

        // 3. PUT /api/pageant/{id} (Update Application)
        group.MapPut("/{id}", async (
            [FromRoute] string id,
            [FromBody] UpdatePageantApplicationRequest request,
            [FromServices] IValidator<UpdatePageantApplicationRequest> validator,
            [FromServices] UpdatePageantApplicationHandler handler,
            ClaimsPrincipal user) =>
        {
            var validationResult = await validator.ValidateAsync(request);
            if (!validationResult.IsValid)
            {
                return Results.ValidationProblem(validationResult.ToDictionary());
            }

            try
            {
                var response = await handler.HandleAsync(id, request, user);
                return Results.Ok(response);
            }
            catch (KeyNotFoundException)
            {
                return Results.NotFound(new { message = "Pageant application not found." });
            }
            catch (UnauthorizedAccessException)
            {
                return Results.Forbid();
            }
            catch (Exception)
            {
                return Results.Problem("An error occurred while updating the application.");
            }
        })
        .RequireAuthorization(policy => policy.RequireRole("Performer", "PERFORMER"))
        .WithName("UpdatePageantApplication");

        // 4. DELETE /api/pageant/{id} (Delete Application)
        group.MapDelete("/{id}", async (
            [FromRoute] string id,
            [FromServices] DeletePageantApplicationHandler handler,
            ClaimsPrincipal user) =>
        {
            try
            {
                await handler.HandleAsync(id, user);
                return Results.NoContent();
            }
            catch (KeyNotFoundException)
            {
                return Results.NotFound(new { message = "Pageant application not found." });
            }
            catch (UnauthorizedAccessException)
            {
                return Results.Forbid();
            }
            catch (Exception)
            {
                return Results.Problem("An error occurred while deleting the application.");
            }
        })
        .RequireAuthorization(policy => policy.RequireRole("Performer", "PERFORMER"))
        .WithName("DeletePageantApplication");

        /*
        group.MapPost("/upload", async (HttpRequest httpRequest, IWebHostEnvironment env) =>
        {
            if (!httpRequest.HasFormContentType || httpRequest.Form.Files.Count == 0)
                return Results.BadRequest(new { message = "No files uploaded." });

            var webRoot = env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
            var uploadFolder = Path.Combine(webRoot, "uploads", "applications");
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
                urls.Add($"{baseUrl}/uploads/applications/{fileName}");
            }

            return Results.Ok(new { urls });
        })
        .DisableAntiforgery()
        .RequireAuthorization(policy => policy.RequireRole("PERFORMER", "Performer"))
        .WithName("UploadApplicantPhotos");

        
        group.MapPost("/upload", async (
            HttpRequest httpRequest,
            [FromServices] IAmazonS3 s3Client,
            IConfiguration config) =>
                {
                    if (!httpRequest.HasFormContentType || httpRequest.Form.Files.Count == 0)
                        return Results.BadRequest(new { message = "No files uploaded." });

                    var bucketName = config["AWS:S3BucketName"] ?? "YOUR-BUCKET-NAME";
                    var region = config["AWS:Region"] ?? "us-east-1";
                    var allowed = new[] { ".jpg", ".jpeg", ".png", ".webp", ".avif" };
                    var urls = new List<string>();

                    foreach (var file in httpRequest.Form.Files)
                    {
                        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
                        if (!allowed.Contains(ext))
                            return Results.BadRequest(new { message = $"Unsupported file type: {ext}" });

                        var key = $"applications/{Guid.NewGuid()}{ext}";


                        await using var stream = file.OpenReadStream();
                        await s3Client.PutObjectAsync(new PutObjectRequest
                        {
                            BucketName = bucketName,
                            Key = key,
                            InputStream = stream,
                            ContentType = file.ContentType
                        });

                        urls.Add($"https://{bucketName}.s3.{region}.amazonaws.com/{key}"); //changed // to :/ to fix the url format
                    }

                    return Results.Ok(new { urls });
                })
        .DisableAntiforgery()
        .RequireAuthorization(policy => policy.RequireRole("PERFORMER", "Performer"))
        .WithName("UploadApplicantPhotos");
        */

        group.MapPost("/upload", async (
            HttpRequest httpRequest,
            [FromServices] IAmazonS3 s3Client,
            IWebHostEnvironment env,
            IConfiguration config) =>
        {
            if (!httpRequest.HasFormContentType || httpRequest.Form.Files.Count == 0)
                return Results.BadRequest(new { message = "No files uploaded." });

            var allowed = new[] { ".jpg", ".jpeg", ".png", ".webp", ".avif" };
            var urls = new List<string>();

            foreach (var file in httpRequest.Form.Files)
            {
                var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
                if (!allowed.Contains(ext))
                    return Results.BadRequest(new { message = $"Unsupported file type: {ext}" });

                var fileName = $"{Guid.NewGuid()}{ext}";

                if (env.IsDevelopment())
                {
                    // Save locally to wwwroot/uploads/applications during Development
                    var webRoot = env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
                    var folder = Path.Combine(webRoot, "uploads", "applications");
                    Directory.CreateDirectory(folder);

                    await using var fs = new FileStream(Path.Combine(folder, fileName), FileMode.Create);
                    await file.CopyToAsync(fs);
                    urls.Add($"{httpRequest.Scheme}://{httpRequest.Host}/uploads/applications/{fileName}");
                }
                else
                {
                    // Upload to Amazon S3 in Production (Lambda)
                    var bucketName = config["AWS:S3BucketName"] ?? "rukpokwu-festival-uploads";
                    var cloudFrontDomain = config["AWS:CloudFrontDomain"] ?? "https://d1ehixyfplgcrv.cloudfront.net/";
                    //var region = config["AWS:Region"] ?? "us-east-1";
                    var key = $"applications/{fileName}";

                    await using var stream = file.OpenReadStream();
                    await s3Client.PutObjectAsync(new PutObjectRequest
                    {
                        BucketName = bucketName,
                        Key = key,
                        InputStream = stream,
                        ContentType = file.ContentType,
                        Headers =
                        {
                            CacheControl = "public, max-age=31536000, immutable"
                        }
                    });
                    //urls.Add($"https://{bucketName}.s3.{region}.amazonaws.com/{key}");
                    urls.Add($"{cloudFrontDomain.TrimEnd('/')}/{key}");
                }
            }

            return Results.Ok(new { urls });
        })
        .DisableAntiforgery()
        .RequireAuthorization(policy => policy.RequireRole("PERFORMER", "Performer"))
        .WithName("UploadApplicantPhotos");


        group.MapGet("/contestants", async ([FromServices] IDynamoDBContext dbContext) =>
        {
            var all = await dbContext.ScanAsync<PageantApplication>(new List<ScanCondition>()).GetRemainingAsync();

            var contestants = all
                .OrderByDescending(a => a.SubmittedAt)
                .Select((a, index) => new
                {
                    id = a.Id,
                    name = a.FullName,
                    initial = string.Concat(
                    a.FullName.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                        .Select(p => char.ToUpperInvariant(p[0]))
                        .Take(2)),
                    age = a.Age,
                    title = a.Category,
                    category = a.Category,
                    description = a.Statement,
                    votes = a.Votes,
                    color = "#8c426d",
                    images = a.Images,
                    gallery = a.Images,
                    contestantNumber = a.ContestantNumber ?? (index + 1).ToString("D2"),
                    hometown = a.Hometown,
                    talent = a.Talent,
                    quote = a.Quote,
                    socialHandle = a.SocialHandle,
                    isFeatured = a.IsFeatured
                });

            return Results.Ok(contestants);
        })
            .AllowAnonymous()
            .WithName("GetPublicContestants");

        // GET /api/pageant/contestants/{id} (Public: Dedicated Contestant Profile Page)
        group.MapGet("/contestants/{id}", async ([FromRoute] string id, [FromServices] IDynamoDBContext dbContext) =>
        {
            var a = await dbContext.LoadAsync<PageantApplication>(id);
            if (a is null) return Results.NotFound(new { message = "Contestant not found." });

            var initials = string.Concat(
                a.FullName.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                    .Select(p => char.ToUpperInvariant(p[0]))
                    .Take(2));

            return Results.Ok(new
            {
                id = a.Id,
                name = a.FullName,
                initial = string.IsNullOrEmpty(initials) ? "C" : initials,
                age = a.Age,
                title = a.Category,
                category = a.Category,
                description = a.Statement,
                votes = a.Votes,
                color = "#8c426d",
                images = a.Images,
                gallery = a.Images,
                submittedAt = a.SubmittedAt
            });
        })
        .AllowAnonymous()
        .WithName("GetPublicContestantById");

        // POST /api/pageant/contestants/{id}/vote
        group.MapPost("/contestants/{id}/vote", async (
            [FromRoute] string id,
            [FromBody] VoteContestantRequest request,
            [FromServices] IValidator<VoteContestantRequest> validator,
            [FromServices] VoteContestantHandler handler,
            CancellationToken cancellationToken) =>
        {
            var validationResult = await validator.ValidateAsync(request, cancellationToken);
            if (!validationResult.IsValid)
            {
                return Results.ValidationProblem(validationResult.ToDictionary());
            }

            var result = await handler.HandleAsync(id, request, cancellationToken);

            if (!result.IsSuccess)
            {
                return Results.Json(new { message = result.ErrorMessage }, statusCode: result.StatusCode);
            }

            return Results.Ok(result.Data);
        })
        .AllowAnonymous()
        .WithName("VoteContestant");


    }
}
