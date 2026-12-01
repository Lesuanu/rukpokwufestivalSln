using FluentValidation;

namespace rukpokwufestivalapi.Features.Festivals.CreateFestivalEvent
{
    public class CreateFestivalEventValidator : AbstractValidator<CreateFestivalEventRequest>
    {
        public CreateFestivalEventValidator()
        {
            RuleFor(x => x.Title).NotEmpty().WithMessage("Title is required");
            RuleFor(x => x.Date).NotEmpty().WithMessage("Date is required");
            RuleFor(x => x.Time).NotEmpty().WithMessage("Time is required");
            RuleFor(x => x.Location).NotEmpty().WithMessage("Location is required");
            RuleFor(x => x.Category).NotEmpty().WithMessage("Category is required");
            RuleFor(x => x.Day).GreaterThanOrEqualTo(0).WithMessage("Day must be 0 or greater");
        }
    }
}
