using Application.Organizer.Requests;
using FluentValidation;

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
