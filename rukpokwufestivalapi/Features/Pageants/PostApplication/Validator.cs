using FluentValidation;

namespace rukpokwufestivalapi.Features.Pageants.PostApplication;

public class SubmitPageantValidator : AbstractValidator<SubmitPageantRequest>
{
    public SubmitPageantValidator()
    {
        RuleFor(x => x.Category)
            .NotEmpty().WithMessage("Category is required.")
            .Must(x => x == "Mr Rukpokwu" || x == "Miss Rukpokwu")
            .WithMessage("Category must be either 'Mr Rukpokwu' or 'Miss Rukpokwu'.");

        RuleFor(x => x.FullName)
            .NotEmpty().WithMessage("Full name is required.")
            .MinimumLength(3).WithMessage("Full name must be at least 3 characters.");

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email is required.")
            .EmailAddress().WithMessage("A valid email address is required.");

        RuleFor(x => x.Phone)
            .NotEmpty().WithMessage("Phone number is required.");

        RuleFor(x => x.Age)
            .NotEmpty().WithMessage("Age is required.")
            .InclusiveBetween(18, 100).WithMessage("You must be between 18 and 100 years old to participate.");

        RuleFor(x => x.Statement)
            .NotEmpty().WithMessage("Your statement is required.")
            .MinimumLength(30).WithMessage("Please write at least 30 characters.")
            .MaximumLength(500).WithMessage("Your statement cannot exceed 500 characters.");

        RuleFor(x => x.AgreeToTerms)
            .Equal(true).WithMessage("You must agree to the terms and conditions.");
    }
}