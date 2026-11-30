using FluentValidation;

namespace rukpokwufestivalapi.Features.PageantEditions;

public class SavePageantEditionValidator : AbstractValidator<SavePageantEditionRequest>
{
    public SavePageantEditionValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("Pageant title is required.")
            .MaximumLength(100).WithMessage("Title cannot exceed 100 characters.");

        RuleFor(x => x.Category)
            .NotEmpty().WithMessage("Category is required.");

        RuleFor(x => x.Year)
            .InclusiveBetween(2000, 2100).WithMessage("Year must be valid.");

        RuleFor(x => x.Status)
            .NotEmpty().WithMessage("Status is required.");

        RuleFor(x => x.Summary)
            .NotEmpty().WithMessage("Summary is required.")
            .MaximumLength(300).WithMessage("Summary cannot exceed 300 characters.");

        RuleFor(x => x.FullStory)
            .NotEmpty().WithMessage("Full story or biography is required.");

        RuleFor(x => x.Images)
            .NotEmpty().WithMessage("At least one cover image is required.");
    }
}
