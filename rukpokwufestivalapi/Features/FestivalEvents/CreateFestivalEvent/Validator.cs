using FluentValidation;

namespace rukpokwufestivalapi.Features.FestivalEvents.CreateFestivalEvent;

public class CreateEventValidator : AbstractValidator<CreateEventRequest>
{
    public CreateEventValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("Event title is required.")
            .MaximumLength(150).WithMessage("Title cannot exceed 150 characters.");

        RuleFor(x => x.Date)
            .NotEmpty().WithMessage("Event date is required.");

        RuleFor(x => x.Time)
            .NotEmpty().WithMessage("Event time is required.");

        RuleFor(x => x.Venue)
            .NotEmpty().WithMessage("Event venue is required.")
            .MaximumLength(150).WithMessage("Venue cannot exceed 150 characters.");

        RuleFor(x => x.Description)
            .NotEmpty().WithMessage("Event description is required.")
            .MaximumLength(2000).WithMessage("Description cannot exceed 2000 characters.");
    }
}