
using FluentValidation;

namespace rukpokwufestivalapi.Features.Tickets;

public class UpsertTicketTierValidator : AbstractValidator<UpsertTicketTierRequest>
{
    public UpsertTicketTierValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(80);
        RuleFor(x => x.Description).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Price).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Remaining).GreaterThanOrEqualTo(0);
        RuleFor(x => x.MaxPerOrder).GreaterThan(0);
        RuleFor(x => x.Perks).NotEmpty().WithMessage("At least one perk is required.");
    }
}

public class CreateTicketOrderValidator : AbstractValidator<CreateTicketOrderRequest>
{
    private static readonly string[] AllowedPaymentMethods =
        { "card", "bank_transfer", "ussd", "mobile_money", "cash_on_arrival" };

    public CreateTicketOrderValidator()
    {
        RuleFor(x => x.Tier).NotEmpty();
        RuleFor(x => x.Quantity).GreaterThan(0);
        RuleFor(x => x.Attendees).NotEmpty().WithMessage("At least one attendee is required.");

        RuleFor(x => x.Buyer).NotNull();
        When(x => x.Buyer is not null, () =>
        {
            RuleFor(x => x.Buyer.FullName).NotEmpty();
            RuleFor(x => x.Buyer.Email).NotEmpty().EmailAddress();
            RuleFor(x => x.Buyer.Phone).NotEmpty();
        });

        RuleFor(x => x.PaymentMethod)
            .Must(m => AllowedPaymentMethods.Contains(m.Trim().ToLowerInvariant()))
            .WithMessage("Invalid payment method.");
    }
}

