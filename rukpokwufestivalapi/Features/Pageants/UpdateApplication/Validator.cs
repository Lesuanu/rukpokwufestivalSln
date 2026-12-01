using FluentValidation;

namespace rukpokwufestivalapi.Features.Pageants.UpdateApplication;

public class UpdatePageantApplicationValidator : AbstractValidator<UpdatePageantApplicationRequest>
{
    public UpdatePageantApplicationValidator()
    {
        RuleFor(x => x.Category)
            .NotEmpty().WithMessage("Category is required.");

        RuleFor(x => x.FullName)
            .NotEmpty().WithMessage("Full name is required.")
            .MinimumLength(3).WithMessage("Full name must be at least 3 characters.")
            .MaximumLength(100).WithMessage("Full name cannot exceed 100 characters.");

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email is required.")
            .EmailAddress().WithMessage("A valid email address is required.");

        RuleFor(x => x.Phone)
            .NotEmpty().WithMessage("Phone number is required.")
            .Matches(@"^[0-9+()\-\s]{7,20}$").WithMessage("Invalid phone number format.");

        RuleFor(x => x.Age)
            .InclusiveBetween(18, 100).WithMessage("Age must be between 18 and 100.");

        RuleFor(x => x.Statement)
            .NotEmpty().WithMessage("Statement is required.")
            .MinimumLength(30).WithMessage("Statement must be at least 30 characters.")
            .MaximumLength(500).WithMessage("Statement cannot exceed 500 characters.");
    }
}
