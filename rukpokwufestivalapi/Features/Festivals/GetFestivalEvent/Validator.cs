using FluentValidation;

namespace rukpokwufestivalapi.Features.Festivals.GetFestivalEvent
{
    public class GetFestivalEventValidator : AbstractValidator<GetFestivalEventRequest>
    {
        public GetFestivalEventValidator()
        {
            RuleFor(x => x.Id).GreaterThan(0).WithMessage("Id must be greater than 0");
        }
    }
}
