using FluentValidation;

namespace rukpokwufestivalapi.Features.Pageants.VoteContestant;

public class VoteContestantValidator : AbstractValidator<VoteContestantRequest>
{
    public VoteContestantValidator()
    {
        RuleFor(x => x.Reference)
            .NotEmpty().WithMessage("Payment reference is required.")
            .MaximumLength(100).WithMessage("Payment reference is too long.");

        RuleFor(x => x.VoteCount)
            .GreaterThanOrEqualTo(1).WithMessage("You must purchase at least 1 vote.")
            .LessThanOrEqualTo(10000).WithMessage("Maximum 10,000 votes per transaction.");
    }
}
