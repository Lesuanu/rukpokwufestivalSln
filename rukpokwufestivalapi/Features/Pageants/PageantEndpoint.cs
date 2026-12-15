using Amazon.DynamoDBv2.DataModel;
using Amazon.DynamoDBv2.DocumentModel;
using Amazon.S3;
using Amazon.S3.Model;
using Domain.Entities;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using rukpokwufestivalapi.Domain.Entities;
using rukpokwufestivalapi.Features.Pageants.DeleteApplication;
using rukpokwufestivalapi.Features.Pageants.GetApplications;
using rukpokwufestivalapi.Features.Pageants.PostApplication;
using rukpokwufestivalapi.Features.Pageants.UpdateApplication;
using rukpokwufestivalapi.Features.Pageants.VoteContestant;
using rukpokwufestivalapi.Features.Tickets;
using rukpokwufestivalapi.Features.Vendors;
using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Headers;
using System.Reflection.Metadata;
using System.Security.AccessControl;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace rukpokwufestivalapi.Features.Pageants;

public record UpdateMyApplicationRequest(
    string? Category,
    string? Phone,
    int Age,
    string? Statement,
    string? Title,
    string? Hometown,
    string? Talent,
    string? Quote,
    string? SocialHandle,
    string? Education,
    List<string>? Images,
    List<string>? Gallery
);

public class UpdateContestantDto
{
    public string? FullName { get; set; }
    public int? Age { get; set; }
    public string? Category { get; set; }
    public string? Title { get; set; }
    public string? Description { get; set; } // Maps to PageantApplication.Statement
    public string? Color { get; set; }
    public string? Hometown { get; set; }
    public string? Education { get; set; }
    public string? Talent { get; set; }
    public string? SocialHandle { get; set; }
    public string? Quote { get; set; }

    // Existing photo URLs the contestant kept (omitted ones are removed)
    public List<string>? ExistingImages { get; set; }
    public List<string>? ExistingGallery { get; set; }

    // Newly uploaded files from <input type="file" multiple>
    public List<IFormFile>? NewImages { get; set; }
    public List<IFormFile>? NewGallery { get; set; }
}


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
            const int maxFiles = 5;
            const long maxFileSizeBytes = 5 * 1024 * 1024; // 

            if (httpRequest.Form.Files.Count > maxFiles)
                return Results.BadRequest(new { message = $"You can upload a maximum of {maxFiles} photos at once." });

            var allowed = new[] { ".jpg", ".jpeg", ".png", ".webp", ".avif" };
            var urls = new List<string>();

            foreach (var file in httpRequest.Form.Files)
            {
                if (file.Length == 0)
                    return Results.BadRequest(new { message = $"File \"{file.FileName}\" is empty." });

                if (file.Length > maxFileSizeBytes)
                    return Results.BadRequest(new { message = $"File \"{file.FileName}\" exceeds the 5MB maximum size limit." });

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
            var rawAll = await dbContext.ScanAsync<PageantApplication>(new List<ScanCondition>()).GetRemainingAsync();
            var hiddenStatuses = new[] { "Rejected", "Disqualified", "Withdrawn" };
            var all = rawAll
                        .Where(a => a.Id != "COUNTER_CONTESTANT_NUMBER")
                        .Where(a => !hiddenStatuses.Contains(a.Status ?? "Pending", StringComparer.OrdinalIgnoreCase))
                        .OrderBy(a => a.SubmittedAt)
                        .ToList();
            // Deduplicate and assign unique sequential RUF-001, RUF-002, RUF-003... numbers
            var usedNumbers = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var nextSeq = 1;

            foreach (var app in all)
            {
                if (!string.IsNullOrWhiteSpace(app.ContestantNumber) && usedNumbers.Add(app.ContestantNumber))
                {
                    var digits = new string(app.ContestantNumber.Where(char.IsDigit).ToArray());
                    if (int.TryParse(digits, out var parsed) && parsed >= nextSeq)
                        nextSeq = parsed + 1;
                    continue;
                }

                string candidate;
                do
                {
                    candidate = $"RUF-{nextSeq:D3}";
                    nextSeq++;
                } while (!usedNumbers.Add(candidate));

                app.ContestantNumber = candidate;
                await dbContext.SaveAsync(app);
            }

            var contestants = all
                .Where(a => string.Equals(a.Status, "Approved", StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(a => a.IsFeatured)
                .OrderByDescending(a => a.SubmittedAt)
                .ThenByDescending(a => a.Votes)
                .Select((a, index) => new
                {
                    id = a.Id,
                    userId = a.UserId,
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
        group.MapGet("/contestants/{id}", async ([FromRoute] string id, [FromServices] IDynamoDBContext dbContext, ClaimsPrincipal user) =>
        {
            var a = await dbContext.LoadAsync<PageantApplication>(id);
            if (a is null) return Results.NotFound(new { message = "Contestant not found." });

            var initials = string.Concat(
                a.FullName.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                    .Select(p => char.ToUpperInvariant(p[0]))
                    .Take(2));

            var isApproved = string.Equals(a.Status, "Approved", StringComparison.OrdinalIgnoreCase);
            if (!isApproved)
            {
                var currentUserId = user.FindFirstValue(ClaimTypes.NameIdentifier)
                                    ?? user.FindFirstValue(JwtRegisteredClaimNames.Sub);
                var isOwner = !string.IsNullOrWhiteSpace(currentUserId) &&
                              string.Equals(a.UserId, currentUserId, StringComparison.OrdinalIgnoreCase);
                var isOrganizer = user.IsInRole("Organizer") || user.IsInRole("ORGANIZER");

                if (!isOwner && !isOrganizer)
                {
                    return Results.NotFound(new { message = "Contestant is not currently active." });
                }
            }

            if (string.IsNullOrWhiteSpace(a.ContestantNumber))
            {
                var allApps = await dbContext.ScanAsync<PageantApplication>(new List<ScanCondition>()).GetRemainingAsync();
                var maxNum = allApps
                    .Select(a => new string((a.ContestantNumber ?? "").Where(char.IsDigit).ToArray()))
                    .Select(d => int.TryParse(d, out var n) ? n : 0)
                    .DefaultIfEmpty(0)
                    .Max();
                a.ContestantNumber = $"RUF-{(maxNum + 1):D3}";
            }

            return Results.Ok(new
            {
                id = a.Id,
                userId = a.UserId, // <-- Used by Angular to check if logged-in user owns this profile
                name = a.FullName,
                initial = string.IsNullOrWhiteSpace(a.FullName) ? "C" : initials,
                age = a.Age,
                title = a.Title ?? $"{a.Category} Contestant",
                description = a.Statement,
                votes = a.Votes,
                images = a.Images,
                gallery = a.Gallery,
                category = a.Category,
                contestantNumber = a.ContestantNumber,
                hometown = a.Hometown,
                education = a.Education,
                talent = a.Talent,
                socialHandle = a.SocialHandle,
                quote = a.Quote,
                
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

        group.MapGet("/my-application", async (
            ClaimsPrincipal user,
            [FromServices] IDynamoDBContext dbContext) =>
            {
            var userId = user.FindFirstValue(ClaimTypes.NameIdentifier)
                         ?? user.FindFirstValue(JwtRegisteredClaimNames.Sub);

            if (string.IsNullOrEmpty(userId))
                return Results.Unauthorized();

            var conditions = new List<ScanCondition>
            {
             new ScanCondition(nameof(PageantApplication.UserId), ScanOperator.Equal, userId)
            };

            var existing = (await dbContext.ScanAsync<PageantApplication>(conditions).GetRemainingAsync())
                .FirstOrDefault();

            return existing is null
                ? Results.NotFound()
                : Results.Ok(existing);
        })
        .RequireAuthorization(policy => policy.RequireRole("Performer", "PERFORMER"))
        .WithName("GetMyPageantApplication");


        group.MapPut("/my-application", async (
            [FromBody] UpdateMyApplicationRequest request,
            ClaimsPrincipal user,
            [FromServices] IDynamoDBContext dbContext) =>
                {
                    var userId = user.FindFirstValue(ClaimTypes.NameIdentifier)
                                 ?? user.FindFirstValue(JwtRegisteredClaimNames.Sub);

                    if (string.IsNullOrEmpty(userId))
                        return Results.Unauthorized();

                    var conditions = new List<ScanCondition>
            {
                new ScanCondition(nameof(PageantApplication.UserId), ScanOperator.Equal, userId)
            };

                    var existing = (await dbContext.ScanAsync<PageantApplication>(conditions).GetRemainingAsync())
                        .FirstOrDefault();

                    if (existing is null)
                        return Results.NotFound(new { message = "No application found to update." });

                    existing.Category = string.IsNullOrWhiteSpace(request.Category) ? existing.Category : request.Category;
                    existing.Phone = string.IsNullOrWhiteSpace(request.Phone) ? existing.Phone : request.Phone;
                    existing.Age = request.Age > 0 ? request.Age : existing.Age;
                    existing.Statement = string.IsNullOrWhiteSpace(request.Statement) ? existing.Statement : request.Statement;

                    existing.Title = request.Title?.Trim();
                    existing.Hometown = request.Hometown?.Trim();
                    existing.Talent = request.Talent?.Trim();
                    existing.Quote = request.Quote?.Trim();
                    existing.SocialHandle = request.SocialHandle?.Trim();
                    existing.Education = request.Education?.Trim();

                    if (request.Images is { Count: > 0 })
                        existing.Images = request.Images;

                    if (request.Gallery is { Count: > 0 })
                        existing.Gallery = request.Gallery;

                    await dbContext.SaveAsync(existing);

                    return Results.Ok(new
                    {
                        message = "Your contestant profile has been updated.",
                        application = existing
                    });
                })
        .RequireAuthorization(policy => policy.RequireRole("Performer", "PERFORMER"))
        .WithName("UpdateMyPageantApplication");

        group.MapPut("/contestants/{id}", async (
        [FromRoute] string id,
        [FromForm] UpdateContestantDto dto,
        ClaimsPrincipal user,
        [FromServices] IDynamoDBContext dbContext,
        [FromServices] IAmazonS3 s3Client,
        IWebHostEnvironment env,
        IConfiguration config,
        HttpRequest httpRequest) =>
            {
                // 1. Verify authenticated user
                var currentUserId = user.FindFirstValue(ClaimTypes.NameIdentifier)
                                    ?? user.FindFirstValue(JwtRegisteredClaimNames.Sub);

                if (string.IsNullOrWhiteSpace(currentUserId))
                    return Results.Unauthorized();

                // 2. Load contestant record from DynamoDB
                var contestant = await dbContext.LoadAsync<PageantApplication>(id);
                if (contestant is null)
                    return Results.NotFound(new { message = "Contestant not found." });

                // 3. Enforce ownership (allow Organizer override if desired)
                var isOwner = string.Equals(contestant.UserId, currentUserId, StringComparison.Ordinal);
                var isOrganizer = user.IsInRole("Organizer") || user.IsInRole("ORGANIZER");
                if (!isOwner && !isOrganizer)
                    return Results.Forbid();

                // 4. Helper to upload new image files (local in Dev, S3 + CloudFront in Prod)
                var allowedExts = new[] { ".jpg", ".jpeg", ".png", ".webp", ".avif" };

                async Task<List<string>> UploadFilesAsync(List<IFormFile>? files)
                {
                    var uploadedUrls = new List<string>();
                    if (files is null || files.Count == 0) return uploadedUrls;

                    var bucketName = config["AWS:S3BucketName"] ?? "rukpokwu-festival-uploads";
                    var cloudFrontDomain = (config["AWS:CloudFrontDomain"] ?? "https://cloudfront.net").TrimEnd('/');

                    foreach (var file in files)
                    {
                        if (file.Length == 0) continue;

                        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
                        if (!allowedExts.Contains(ext))
                            throw new InvalidOperationException($"Unsupported file type: {ext}");

                        var fileName = $"{Guid.NewGuid()}{ext}";

                        if (env.IsDevelopment())
                        {
                            var webRoot = env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
                            var folder = Path.Combine(webRoot, "uploads", "applications");
                            Directory.CreateDirectory(folder);

                            await using var fs = new FileStream(Path.Combine(folder, fileName), FileMode.Create);
                            await file.CopyToAsync(fs);
                            uploadedUrls.Add($"{httpRequest.Scheme}://{httpRequest.Host}/uploads/applications/{fileName}");
                        }
                        else
                        {
                            var key = $"applications/{fileName}";
                            await using var stream = file.OpenReadStream();
                            await s3Client.PutObjectAsync(new PutObjectRequest
                            {
                                BucketName = bucketName,
                                Key = key,
                                InputStream = stream,
                                ContentType = file.ContentType,
                                Headers = { CacheControl = "public, max-age=31536000, immutable" }
                            });
                            uploadedUrls.Add($"{cloudFrontDomain}/{key}");
                        }
                    }

                    return uploadedUrls;
                }

                // 5. Merge kept existing photos + newly uploaded photos
                List<string> newImageUrls;
                List<string> newGalleryUrls;
                try
                {
                    newImageUrls = await UploadFilesAsync(dto.NewImages);
                    newGalleryUrls = await UploadFilesAsync(dto.NewGallery);
                }
                catch (InvalidOperationException ex)
                {
                    return Results.BadRequest(new { message = ex.Message });
                }



                var keptImages = NormalizeUrlList(dto.ExistingImages);
                contestant.Images = keptImages.Concat(newImageUrls).ToList();

                var keptGallery = NormalizeUrlList(dto.ExistingGallery);
                contestant.Gallery = keptGallery.Concat(newGalleryUrls).ToList();

                // 6. Update editable profile fields (Votes, Id, UserId, Status stay protected)
                if (!string.IsNullOrWhiteSpace(dto.FullName)) contestant.FullName = dto.FullName.Trim();
                if (dto.Age is > 0) contestant.Age = dto.Age.Value;
                if (!string.IsNullOrWhiteSpace(dto.Category)) contestant.Category = dto.Category.Trim();
                if (dto.Title is not null) contestant.Title = dto.Title.Trim();
                if (dto.Description is not null) contestant.Statement = dto.Description.Trim();
                //if (!string.IsNullOrWhiteSpace(dto.Color)) contestant.Color = dto.Color.Trim();
                if (dto.Hometown is not null) contestant.Hometown = dto.Hometown.Trim();
                if (dto.Education is not null) contestant.Education = dto.Education.Trim();
                if (dto.Talent is not null) contestant.Talent = dto.Talent.Trim();
                if (dto.SocialHandle is not null) contestant.SocialHandle = dto.SocialHandle.Trim();
                if (dto.Quote is not null) contestant.Quote = dto.Quote.Trim();

                await dbContext.SaveAsync(contestant);

                return Results.Ok(new
                {
                    message = "Profile updated successfully.",
                    contestant = new
                    {
                        id = contestant.Id,
                        userId = contestant.UserId,
                        name = contestant.FullName,
                        age = contestant.Age,
                        category = contestant.Category,
                        title = contestant.Title,
                        description = contestant.Statement,
                        //color = contestant.Color,
                        hometown = contestant.Hometown,
                        education = contestant.Education,
                        talent = contestant.Talent,
                        socialHandle = contestant.SocialHandle,
                        quote = contestant.Quote,
                        images = contestant.Images,
                        gallery = contestant.Gallery,
                        votes = contestant.Votes
                    }
                });
            })
            .DisableAntiforgery()
            .RequireAuthorization(policy => policy.RequireRole("Performer", "PERFORMER", "Organizer", "ORGANIZER"))
            .WithName("UpdateContestant");


        app.MapPost("/api/paystack/webhook", async (
            HttpRequest request,
            IConfiguration config,
            [FromServices] VoteContestantHandler voteHandler,
            [FromServices] TicketOrderHandlers ticketOrderHandlers,
            [FromServices] VendorHandlers vendorHandlers,
            CancellationToken cancellationToken) =>
        {
            using var reader = new StreamReader(request.Body);
            var rawBody = await reader.ReadToEndAsync(cancellationToken);

            // 1. Verify Paystack HMAC-SHA512 signature
            var secretKey = config["Paystack:SecretKey"];
            var signature = request.Headers["x-paystack-signature"].FirstOrDefault();

            if (string.IsNullOrWhiteSpace(secretKey) || string.IsNullOrWhiteSpace(signature))
                return Results.Unauthorized();

            using var hmac = new HMACSHA512(Encoding.UTF8.GetBytes(secretKey));
            var expectedSig = Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(rawBody))).ToLowerInvariant();

            if (!CryptographicOperations.FixedTimeEquals(
                    Encoding.UTF8.GetBytes(expectedSig),
                    Encoding.UTF8.GetBytes(signature.ToLowerInvariant())))
            {
                return Results.Unauthorized();
            }

            // 2. Parse charge.success event
            using var doc = JsonDocument.Parse(rawBody);
            if (!doc.RootElement.TryGetProperty("event", out var evt) || evt.GetString() != "charge.success")
                return Results.Ok();

            var data = doc.RootElement.GetProperty("data");
            var reference = data.GetProperty("reference").GetString();
            if (string.IsNullOrWhiteSpace(reference) || !data.TryGetProperty("metadata", out var metadata))
                return Results.Ok();

            // 1. Ticket order payment (RUF-TKT-...)
            if (reference.StartsWith("RUF-TKT-", StringComparison.OrdinalIgnoreCase))
            {
                await ticketOrderHandlers.VerifyOrderPaymentAsync(reference);
                return Results.Ok();
            }

            if (reference.StartsWith("RUF-VND-", StringComparison.OrdinalIgnoreCase))
            {
                await vendorHandlers.VerifyStallPaymentAsync(reference);
                return Results.Ok();
            }


            var contestantId = metadata.TryGetProperty("contestantId", out var cid) ? cid.GetString() : null;
            var voteCount = metadata.TryGetProperty("voteCount", out var vc) && vc.TryGetInt32(out var parsedVotes)
                ? parsedVotes
                : 1;

            if (string.IsNullOrWhiteSpace(contestantId) || voteCount <= 0)
                return Results.Ok();

            // 3. Reuse VoteContestantHandler (skips automatically if onSuccess already credited it)
            await voteHandler.HandleAsync(
                contestantId,
                new VoteContestantRequest(reference, voteCount),
                cancellationToken);

            return Results.Ok();
        })
        .AllowAnonymous()
        .WithName("PaystackWebhook");

        // POST /api/pageant/contestants/{id}/initialize-vote
        group.MapPost("/contestants/{id}/initialize-vote", async (
            [FromRoute] string id,
            [FromBody] InitializeVoteRequest request,
            [FromServices] IDynamoDBContext dbContext,
            [FromServices] IHttpClientFactory httpClientFactory,
            IConfiguration config,
            CancellationToken cancellationToken) =>
        {
            var contestant = await dbContext.LoadAsync<PageantApplication>(id, cancellationToken);
            if (contestant is null)
                return Results.NotFound(new { message = "Contestant not found." });

            var voteCount = Math.Max(1, request.VoteCount);
            var amountKobo = voteCount * 10_000L; // ₦100 per vote
            var email = !string.IsNullOrWhiteSpace(request.Email) && request.Email.Contains('@')
                ? request.Email.Trim()
                : "payments@rufest.org";

            var secretKey = config["Paystack:SecretKey"];
            if (string.IsNullOrWhiteSpace(secretKey))
                return Results.Problem("Paystack secret key is not configured.");

            var frontendUrl = (config["Frontend:BaseUrl"] ?? "https://rufest.org").TrimEnd('/');
            var reference = $"rufest_{contestant.Id}_{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}";

            var client = httpClientFactory.CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", secretKey);

            var payload = new
            {
                email,
                amount = amountKobo,
                currency = "NGN",
                reference,
                callback_url = $"{frontendUrl}/contestants/{contestant.Id}",
                channels = new[] { "bank_transfer", "bank", "ussd", "card", "qr" },
                metadata = new
                {
                    contestantId = contestant.Id,
                    contestantName = contestant.FullName,
                    voteCount
                }
            };

            var response = await client.PostAsJsonAsync(
                    "https://api.paystack.co/transaction/initialize",
                    payload,
                    cancellationToken);

            var rawJson = await response.Content.ReadAsStringAsync(cancellationToken);
            if (!response.IsSuccessStatusCode)
                return Results.BadRequest(new { message = "Could not start Paystack checkout.", details = rawJson });

            using var doc = JsonDocument.Parse(rawJson);
            var authUrl = doc.RootElement.GetProperty("data").GetProperty("authorization_url").GetString();

            return Results.Ok(new { authorizationUrl = authUrl, reference });
        })
        .AllowAnonymous()
        .WithName("InitializeContestantVote");
    }
    public record InitializeVoteRequest(int VoteCount, string? Email);
    static List<string> NormalizeUrlList(List<string>? rawList)
    {
        var result = new List<string>();
        if (rawList is null) return result;

        foreach (var item in rawList)
        {
            if (string.IsNullOrWhiteSpace(item)) continue;
            var trimmed = item.Trim();

            if (trimmed.StartsWith("["))
            {
                var parsed = JsonSerializer.Deserialize<List<string>>(trimmed);
                if (parsed is not null)
                    result.AddRange(parsed.Where(u => !string.IsNullOrWhiteSpace(u)));
            }
            else
            {
                result.Add(trimmed);
            }
        }

        return result.Distinct().ToList();
    }
}


