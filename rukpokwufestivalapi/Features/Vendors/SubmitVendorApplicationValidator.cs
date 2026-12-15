namespace rukpokwufestivalapi.Features.Vendors;

using FluentValidation;

public class SubmitVendorApplicationValidator : AbstractValidator<SubmitVendorApplicationRequest>
{
    public SubmitVendorApplicationValidator()
    {
        RuleFor(x => x.BusinessName)
            .NotEmpty().WithMessage("Business Name is required.")
            .MaximumLength(120);

        RuleFor(x => x.Category)
            .NotEmpty().WithMessage("Vendor Category is required.")
            .MaximumLength(80);

        RuleFor(x => x.Description)
            .NotEmpty().WithMessage("Please describe what you will be selling.")
            .MaximumLength(1000);
    }
}
