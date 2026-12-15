namespace rukpokwufestivalapi.Features.LineUp;

using Amazon.DynamoDBv2.DataModel;
using Domain.Entities;
using rukpokwufestivalapi.Features.Services;

public class LineupHandlers
{
    private readonly IDynamoDBContext _dbContext;
    private readonly IEmailService _emailService;

    public LineupHandlers(IDynamoDBContext dbContext, IEmailService emailService)
    {
        _dbContext = dbContext;
        _emailService = emailService;
    }

    private static LineupApplicationResponse ToResponse(LineupApplication x) => new(
        x.Id, x.RoleType, x.DisplayName, x.ContactName, x.Email, x.Phone,
        x.Category, x.Bio, x.ImageUrl, x.SocialOrPortfolioUrl,
        x.AssignedSlotOrBooth, x.Status, x.RejectionReason,
        x.IsHeadlinerOrFeatured, x.CreatedAt
    );

    public async Task<LineupActionResponse> SubmitAsync(SubmitLineupApplicationRequest req)
    {
        var normalizedRole = string.Equals(req.RoleType, "Vendor", StringComparison.OrdinalIgnoreCase)
            ? "Vendor"
            : "Performer";

        var entity = new LineupApplication
        {
            Id = Guid.NewGuid().ToString(),
            RoleType = normalizedRole,
            DisplayName = req.DisplayName.Trim(),
            ContactName = req.ContactName.Trim(),
            Email = req.Email.Trim().ToLowerInvariant(),
            Phone = req.Phone.Trim(),
            Category = req.Category.Trim(),
            Bio = req.Bio.Trim(),
            ImageUrl = req.ImageUrl?.Trim() ?? string.Empty,
            SocialOrPortfolioUrl = req.SocialOrPortfolioUrl?.Trim(),
            Status = "Pending",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        await _dbContext.SaveAsync(entity);

        try
        {
            await _emailService.SendEmailAsync(
                to: entity.Email,
                subject: $"RUFEST {normalizedRole} Application Received — {entity.DisplayName}",
                htmlBody: $"<p>Hello <strong>{entity.ContactName}</strong>,</p><p>We have received your RUFEST {normalizedRole.ToLower()} application for <strong>{entity.DisplayName}</strong> ({entity.Category}). Our festival committee will review it and notify you shortly.</p>"
            );
        }
        catch { }

        return new LineupActionResponse(true, $"{normalizedRole} application submitted!", ToResponse(entity));
    }

    public async Task<List<LineupApplicationResponse>> GetPublicApprovedAsync(string? roleType = null)
    {
        var all = await _dbContext.ScanAsync<LineupApplication>(new List<ScanCondition>()).GetRemainingAsync();
        return all
            .Where(x => string.Equals(x.Status, "Approved", StringComparison.OrdinalIgnoreCase))
            .Where(x => string.IsNullOrWhiteSpace(roleType) || string.Equals(x.RoleType, roleType, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(x => x.IsHeadlinerOrFeatured)
            .ThenBy(x => x.DisplayName)
            .Select(ToResponse)
            .ToList();
    }

    public async Task<List<LineupApplicationResponse>> GetAllForOrganizerAsync()
    {
        var all = await _dbContext.ScanAsync<LineupApplication>(new List<ScanCondition>()).GetRemainingAsync();
        return all.OrderByDescending(x => x.CreatedAt).Select(ToResponse).ToList();
    }

    public async Task<LineupActionResponse?> ReviewAsync(string id, ReviewLineupApplicationRequest req)
    {
        var entity = await _dbContext.LoadAsync<LineupApplication>(id);
        if (entity is null) return null;

        entity.Status = req.Status.Trim();
        if (req.AssignedSlotOrBooth is not null)
            entity.AssignedSlotOrBooth = req.AssignedSlotOrBooth.Trim();
        if (req.RejectionReason is not null)
            entity.RejectionReason = req.RejectionReason.Trim();
        if (req.IsHeadlinerOrFeatured.HasValue)
            entity.IsHeadlinerOrFeatured = req.IsHeadlinerOrFeatured.Value;
        entity.UpdatedAt = DateTime.UtcNow;

        await _dbContext.SaveAsync(entity);

        // Notify applicant via Brevo when Approved or Rejected
        if (string.Equals(entity.Status, "Approved", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(entity.Status, "Rejected", StringComparison.OrdinalIgnoreCase))
        {
            var isApproved = string.Equals(entity.Status, "Approved", StringComparison.OrdinalIgnoreCase);
            var slotNote = !string.IsNullOrWhiteSpace(entity.AssignedSlotOrBooth)
                ? $"<p><strong>Assigned Stage Slot / Booth:</strong> {entity.AssignedSlotOrBooth}</p>"
                : "";
            var reasonNote = !isApproved && !string.IsNullOrWhiteSpace(entity.RejectionReason)
                ? $"<p><strong>Note:</strong> {entity.RejectionReason}</p>"
                : "";

            try
            {
                await _emailService.SendEmailAsync(
                    to: entity.Email,
                    subject: $"RUFEST {entity.RoleType} Application {entity.Status} — {entity.DisplayName}",
                    htmlBody: isApproved
                        ? $"<p>Congratulations <strong>{entity.DisplayName}</strong>!</p><p>Your RUFEST {entity.RoleType.ToLower()} application has been <strong>APPROVED</strong>.</p>{slotNote}<p>Dates: Dec 30, 2026 – Jan 1, 2027 • State Primary School Field, Rukpokwu.</p>"
                        : $"<p>Hello <strong>{entity.ContactName}</strong>,</p><p>Thank you for applying as a {entity.RoleType.ToLower()} for RUFEST. Unfortunately, we could not approve <strong>{entity.DisplayName}</strong> at this time.</p>{reasonNote}"
                );
            }
            catch { }
        }

        return new LineupActionResponse(true, $"{entity.DisplayName} marked as {entity.Status}.", ToResponse(entity));
    }

    public async Task<LineupActionResponse?> DeleteAsync(string id)
    {
        var entity = await _dbContext.LoadAsync<LineupApplication>(id);
        if (entity is null) return null;

        await _dbContext.DeleteAsync(entity);
        return new LineupActionResponse(true, $"Deleted {entity.DisplayName}.");
    }
}
