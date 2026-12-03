using FluentValidation;

namespace Application.Features.Authentication.PromoteOrganizer;

public class PromoteOrganizerValidator : AbstractValidator<PromoteOrganizerRequest>
{
    public PromoteOrganizerValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("User email is required.")
            .EmailAddress().WithMessage("A valid email address is required.");

        RuleFor(x => x.SecretKey)
            .NotEmpty().WithMessage("Admin secret key is required.");
    }
}
