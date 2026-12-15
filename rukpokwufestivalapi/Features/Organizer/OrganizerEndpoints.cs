using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.DataModel;
using Amazon.DynamoDBv2.Model;
using Application.Organizer.Requests;
using Domain.Entities;
using FluentValidation;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using rukpokwufestivalapi.Domain.Entities;
using rukpokwufestivalapi.Entities;
using rukpokwufestivalapi.Features.NewsLetter;
using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text.Json;

namespace rukpokwufestivalapi.Features.Organizer;

public static class OrganizerEndpoints
{
    public record CreateOrganizerAccessRequest(string Phone, string? Department, string Reason);
    public record ReviewOrganizerAccessRequest(string Status);
    public record UpdateEventStatusRequest(string Status, bool? IsManual = true);
    public static void MapOrganizerEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/organizer")
            .RequireAuthorization(policy => policy.RequireRole("Organizer", "ORGANIZER"));

        var newsletterGroup = app.MapGroup("/api/organizer/newsletter")
            .RequireAuthorization(policy => policy.RequireRole("Organizer", "ORGANIZER"));

        // 1. GET /api/organizer/overview
        group.MapGet("/overview", async (
            [FromServices] GetOrganizerOverviewHandler handler) =>
        {
            var result = await handler.HandleAsync();
            return Results.Ok(result);
        })
        .WithName("GetOrganizerOverview");

        // 2. PATCH /api/organizer/applications/{id}/status
        group.MapMethods("/applications/{id}/status", ["PATCH", "PUT"], async (
            [FromRoute] string id,
            [FromBody] UpdateApplicationStatusRequest request,
            [FromServices] IValidator<UpdateApplicationStatusRequest> validator,
            [FromServices] UpdateApplicationStatusHandler handler) =>
        {
            var validation = await validator.ValidateAsync(request);
            if (!validation.IsValid)
                return Results.ValidationProblem(validation.ToDictionary());

            var result = await handler.HandleAsync(id, request);
            return result is null
                ? Results.NotFound(new { message = "Application not found." })
                : Results.Ok(result);
        })
        .WithName("UpdateApplicationStatus");

        // 3. DELETE /api/organizer/applications/{id}
        group.MapDelete("/applications/{id}", async (
            [FromRoute] string id,
            [FromServices] DeleteApplicationHandler handler) =>
        {
            var result = await handler.HandleAsync(id);
            return result is null
                ? Results.NotFound(new { message = "Application not found." })
                : Results.Ok(result);
        })
        .WithName("DeletePageantApplication2");

        // 4. PUT /api/organizer/users/{id}/roles
        /*
        group.MapPut("/users/{id}/roles", async (
            [FromRoute] string id,
            [FromBody] ManageUserRolesRequest request,
            [FromServices] IValidator<ManageUserRolesRequest> validator,
            [FromServices] ManageUserRolesHandler handler) =>
        {
            var validation = await validator.ValidateAsync(request);
            if (!validation.IsValid)
                return Results.ValidationProblem(validation.ToDictionary());

            var result = await handler.HandleAsync(id, request);
            return result is null
                ? Results.NotFound(new { message = "User not found." })
                : Results.Ok(result);
        })
        .WithName("ManageUserRoles");*/
        group.MapPut("/users/{userId}/roles", async (
            string userId,
            [FromBody] ManageUserRolesRequest request,
            IValidator<ManageUserRolesRequest> validator, 
            [FromServices] ManageUserRolesHandler handler) =>
                {
                    // 1. Validate
                    var validationResult = await validator.ValidateAsync(request);
                    if (!validationResult.IsValid)
                    {
                        return Results.ValidationProblem(validationResult.ToDictionary());
                    }

                    // 2. Handle
                    var result = await handler.HandleAsync(userId, request);
                    if (result == null) return Results.NotFound();
                    return Results.Ok(result);
                });

        // 1. POST /api/organizer/request-access (Any logged-in user requests Organizer role)
        app.MapPost("/api/organizer/request-access", async (
            [FromBody] CreateOrganizerAccessRequest request,
            ClaimsPrincipal principal,
            [FromServices] IDynamoDBContext dbContext,
            [FromServices] UserManager<ApplicationUser> userManager) =>
        {
            if (string.IsNullOrWhiteSpace(request.Phone) || string.IsNullOrWhiteSpace(request.Reason))
                return Results.BadRequest(new { message = "Phone number and reason are required." });

            var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier)
                         ?? principal.FindFirstValue(JwtRegisteredClaimNames.Sub);

            var user = !string.IsNullOrWhiteSpace(userId) ? await userManager.FindByIdAsync(userId) : null;
            if (user is null) return Results.Unauthorized();

            if (user.Roles?.Any(r => r.Equals("Organizer", StringComparison.OrdinalIgnoreCase)) == true)
                return Results.BadRequest(new { message = "You already have Organizer access." });

            var existing = (await dbContext.ScanAsync<OrganizerRequest>(new List<ScanCondition>()).GetRemainingAsync())
                .FirstOrDefault(r => r.UserId == user.Id && r.Status == "Pending");

            if (existing is not null)
                return Results.Conflict(new { message = "Your Organizer access request is already pending review." });

            var item = new OrganizerRequest
            {
                Id = Guid.NewGuid().ToString(),
                UserId = user.Id,
                FullName = $"{user.FirstName} {user.LastName}".Trim(),
                Email = user.Email ?? string.Empty,
                Phone = request.Phone.Trim(),
                Department = string.IsNullOrWhiteSpace(request.Department) ? "General Committee" : request.Department.Trim(),
                Reason = request.Reason.Trim(),
                Status = "Pending",
                RequestedAt = DateTime.UtcNow
            };

            await dbContext.SaveAsync(item);
            return Results.Ok(new { message = "Organizer request submitted! A committee admin will review it shortly.", request = item });
        })
        .RequireAuthorization()
        .WithName("RequestOrganizerAccess");

        // 2. PATCH /api/organizer/requests/{id} (Existing Organizer approves or rejects)
        group.MapPatch("/requests/{id}", async (
            [FromRoute] string id,
            [FromBody] ReviewOrganizerAccessRequest request,
            [FromServices] IDynamoDBContext dbContext,
            [FromServices] UserManager<ApplicationUser> userManager) =>
        {
            var reqItem = await dbContext.LoadAsync<OrganizerRequest>(id);
            if (reqItem is null) return Results.NotFound(new { message = "Request not found." });

            if (string.Equals(request.Status, "Approved", StringComparison.OrdinalIgnoreCase))
            {
                reqItem.Status = "Approved";
                var targetUser = await userManager.FindByIdAsync(reqItem.UserId);
                if (targetUser is not null)
                {
                    targetUser.Roles ??= new List<string>();
                    if (!targetUser.Roles.Contains("Organizer", StringComparer.OrdinalIgnoreCase))
                    {
                        targetUser.Roles.Add("Organizer");
                        await userManager.UpdateAsync(targetUser);
                    }
                }
            }
            else if (string.Equals(request.Status, "Rejected", StringComparison.OrdinalIgnoreCase))
            {
                reqItem.Status = "Rejected";
            }
            else
            {
                return Results.BadRequest(new { message = "Status must be Approved or Rejected." });
            }

            await dbContext.SaveAsync(reqItem);
            return Results.Ok(new { message = $"Request {reqItem.Status.ToLower()} for {reqItem.FullName}." });
        })
        .WithName("ReviewOrganizerRequest");

        // POST /api/organizer/reconcile-votes
        group.MapPost("/reconcile-votes", async (
            [FromServices] IDynamoDBContext dbContext,
            [FromServices] IAmazonDynamoDB dynamoDb,
            [FromServices] IHttpClientFactory httpClientFactory,
            IConfiguration config,
            CancellationToken cancellationToken) =>
        {
            var secretKey = config["Paystack:SecretKey"];
            if (string.IsNullOrWhiteSpace(secretKey))
                return Results.Problem("Paystack:SecretKey is not configured.");

            var client = httpClientFactory.CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", secretKey);

            // Fetch up to 100 successful transactions from Paystack
            var res = await client.GetAsync(
                "https://api.paystack.co/transaction?status=success&perPage=100",
                cancellationToken);

            if (!res.IsSuccessStatusCode)
                return Results.BadRequest(new { message = "Could not fetch transactions from Paystack." });

            using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync(cancellationToken));
            var txArray = doc.RootElement.GetProperty("data");

            int creditedCount = 0;
            int totalVotesRecovered = 0;
            var details = new List<string>();

            foreach (var tx in txArray.EnumerateArray())
            {
                var reference = tx.GetProperty("reference").GetString();
                if (string.IsNullOrWhiteSpace(reference)) continue;

                // 1. Skip if already credited in VoteTransactions
                var alreadyProcessed = await dbContext.LoadAsync<VoteTransaction>(reference, cancellationToken);
                if (alreadyProcessed is not null) continue;

                // 2. Extract contestantId & voteCount from metadata (or parse from reference rufest_{id}_{ts})
                string? contestantId = null;
                int voteCount = 0;

                if (tx.TryGetProperty("metadata", out var meta) && meta.ValueKind == JsonValueKind.Object)
                {
                    if (meta.TryGetProperty("contestantId", out var cidProp))
                        contestantId = cidProp.GetString();

                    if (meta.TryGetProperty("voteCount", out var vcProp))
                    {
                        if (vcProp.ValueKind == JsonValueKind.Number) voteCount = vcProp.GetInt32();
                        else if (vcProp.ValueKind == JsonValueKind.String) int.TryParse(vcProp.GetString(), out voteCount);
                    }
                }

                // Fallback: parse contestantId from reference ("rufest_{contestantId}_{timestamp}")
                if (string.IsNullOrWhiteSpace(contestantId) && reference.StartsWith("rufest_"))
                {
                    var parts = reference.Split('_');
                    if (parts.Length >= 3) contestantId = parts[1];
                }

                var amountKobo = tx.GetProperty("amount").GetInt64();
                if (voteCount <= 0)
                    voteCount = (int)(amountKobo / 10_000L); // ₦100 = 10,000 kobo per vote

                if (string.IsNullOrWhiteSpace(contestantId) || voteCount <= 0) continue;

                var contestant = await dbContext.LoadAsync<PageantApplication>(contestantId, cancellationToken);
                if (contestant is null) continue;

                var voterEmail = tx.TryGetProperty("customer", out var cust) && cust.TryGetProperty("email", out var em)
                    ? em.GetString() ?? string.Empty
                    : string.Empty;

                // 3. Save VoteTransaction record so it can never be double-counted
                await dbContext.SaveAsync(new VoteTransaction
                {
                    Reference = reference,
                    ContestantId = contestant.Id,
                    VotesAdded = voteCount,
                    AmountPaidKobo = amountKobo,
                    VoterEmail = voterEmail,
                    VerifiedAt = DateTime.UtcNow
                }, cancellationToken);

                // 4. Atomically add missed votes to PageantApplications
                await dynamoDb.UpdateItemAsync(new UpdateItemRequest
                {
                    TableName = "PageantApplications",
                    Key = new Dictionary<string, AttributeValue>
                    {
                        ["Id"] = new AttributeValue { S = contestant.Id }
                    },
                    UpdateExpression = "ADD Votes :inc",
                    ExpressionAttributeValues = new Dictionary<string, AttributeValue>
                    {
                        [":inc"] = new AttributeValue { N = voteCount.ToString() }
                    }
                }, cancellationToken);

                creditedCount++;
                totalVotesRecovered += voteCount;
                details.Add($"{contestant.FullName}: +{voteCount} vote(s) ({reference})");
            }

            return Results.Ok(new
            {
                message = creditedCount == 0
                    ? "All Paystack transactions are already up to date!"
                    : $"Recovered {totalVotesRecovered} vote(s) across {creditedCount} missed transaction(s).",
                creditedCount,
                totalVotesRecovered,
                details
            });
        })
        .WithName("ReconcilePaystackVotes");

        group.MapPatch("/events/{id}/status", async (
            [FromRoute] string id,
            [FromBody] UpdateEventStatusRequest request,
            [FromServices] IDynamoDBContext dbContext) =>
                {
                    var allowed = new[] { "NotStarted", "InProgress", "Completed" };
                    var matched = allowed.FirstOrDefault(s =>
                        string.Equals(s, request.Status?.Trim(), StringComparison.OrdinalIgnoreCase));

                    if (matched is null)
                        return Results.BadRequest(new { message = "Status must be NotStarted, InProgress, or Completed." });

                    var ev = await dbContext.LoadAsync<FestivalEvent>(id);
                    if (ev is null)
                        return Results.NotFound(new { message = "Event not found." });

                    ev.Status = matched;
                    ev.IsManualStatus = request.IsManual ?? true;

                    await dbContext.SaveAsync(ev);

                    return Results.Ok(new
                    {
                        message = $"{ev.Title} marked as {matched}.",
                        status = ev.Status,
                        isManualStatus = ev.IsManualStatus
                    });
                })
        .WithName("UpdateEventStatus");

        newsletterGroup.MapGet("/subscribers", async (
            [FromServices] NewsletterBroadcastHandler handler) =>
            Results.Ok(await handler.GetSubscribersAsync()));

        newsletterGroup.MapPost("/broadcast", async (
            [FromBody] BroadcastNewsletterRequest request,
            [FromServices] NewsletterBroadcastHandler handler) =>
        {
            var result = await handler.BroadcastAsync(request);
            return result.Success ? Results.Ok(result) : Results.BadRequest(result);
        });

    }
}
