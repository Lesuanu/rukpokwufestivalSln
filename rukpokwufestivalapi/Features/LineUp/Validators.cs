namespace rukpokwufestivalapi.Features.LineUp;

using FluentValidation;


public class SubmitLineupApplicationValidator : AbstractValidator<SubmitLineupApplicationRequest>
{
    public SubmitLineupApplicationValidator()
    {
        RuleFor(x => x.RoleType)
            .Must(r => string.Equals(r, "Performer", StringComparison.OrdinalIgnoreCase) ||
                       string.Equals(r, "Vendor", StringComparison.OrdinalIgnoreCase))
            .WithMessage("RoleType must be either Performer or Vendor.");

        RuleFor(x => x.DisplayName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.ContactName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.Phone).NotEmpty().MaximumLength(25);
        RuleFor(x => x.Category).NotEmpty().MaximumLength(60);
        RuleFor(x => x.Bio).NotEmpty().MinimumLength(10).MaximumLength(1000);
    }
}
