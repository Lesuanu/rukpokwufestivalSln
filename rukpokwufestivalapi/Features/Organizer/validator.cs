using Application.Organizer.Requests;
using FluentValidation;

namespace Application.Organizer.Validators;

public class UpdateApplicationStatusValidator : AbstractValidator<UpdateApplicationStatusRequest>
{
    private static readonly string[] AllowedStatuses =
        { "Pending", "Approved", "Rejected", "Disqualified", "Withdrawn" };

    public UpdateApplicationStatusValidator()
    {
        RuleFor(x => x)
            .Must(x =>
                !string.IsNullOrWhiteSpace(x.Status) ||
                x.IsFeatured.HasValue ||
                x.IsFinalist.HasValue ||
                x.IsWinner.HasValue ||
                !string.IsNullOrWhiteSpace(x.WinnerTitle))
            .WithMessage("At least one update field must be provided.");

        When(x => !string.IsNullOrWhiteSpace(x.Status), () =>
        {
            RuleFor(x => x.Status!)
                .Must(s => AllowedStatuses.Contains(s.Trim(), StringComparer.OrdinalIgnoreCase))
                .WithMessage("Status must be Pending, Approved, Rejected, Disqualified, or Withdrawn.");
        });

        When(x => string.Equals(x.Status?.Trim(), "Disqualified", StringComparison.OrdinalIgnoreCase), () =>
        {
            RuleFor(x => x.Reason)
                .NotEmpty().WithMessage("A reason is required when disqualifying a contestant.");
        });
    }
}


public class ManageUserRolesValidator : AbstractValidator<ManageUserRolesRequest>
{
    private static readonly string[] AllowedRoles = { "Attendee", "Performer", "Vendor", "Volunteer", "Organizer" };

    public ManageUserRolesValidator()
    {
        RuleFor(x => x.Roles)
            .NotNull().WithMessage("Roles list is required.");

        RuleForEach(x => x.Roles)
            .NotEmpty().WithMessage("Role name cannot be empty.")
            .Must(r => AllowedRoles.Contains(r.Trim(), StringComparer.OrdinalIgnoreCase))
            .WithMessage("Invalid role specified.");
    }
}
