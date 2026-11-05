using FluentValidation;

namespace Shop.Application.Modules.Payments;

public class InitiatePaymentRequestValidator : AbstractValidator<InitiatePaymentRequestDto>
{
    public InitiatePaymentRequestValidator()
    {
        RuleFor(x => x.ProviderName)
            .NotEmpty().WithMessage("Payment provider name is required.")
            .MaximumLength(50).WithMessage("Provider name cannot exceed 50 characters.");
    }
}

public class RefundPaymentRequestValidator : AbstractValidator<RefundPaymentRequestDto>
{
    public RefundPaymentRequestValidator()
    {
        RuleFor(x => x.Amount)
            .GreaterThan(0).WithMessage("Refund amount must be greater than zero.");

        RuleFor(x => x.Reason)
            .NotEmpty().WithMessage("Refund reason is required.")
            .MaximumLength(500).WithMessage("Refund reason cannot exceed 500 characters.");
    }
}
