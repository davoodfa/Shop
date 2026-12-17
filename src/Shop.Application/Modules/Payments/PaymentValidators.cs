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

public class CreatePaymentGatewayValidator : AbstractValidator<CreatePaymentGatewayDto>
{
    public CreatePaymentGatewayValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("شناسه درگاه الزامی است.")
            .MaximumLength(100).WithMessage("شناسه درگاه نمی‌تواند بیشتر از ۱۰۰ کاراکتر باشد.")
            .Matches("^[a-zA-Z0-9_-]+$").WithMessage("شناسه درگاه باید فقط شامل حروف انگلیسی، اعداد، خط فاصله یا زیرخط باشد.");

        RuleFor(x => x.DisplayName)
            .NotEmpty().WithMessage("عنوان نمایشی درگاه الزامی است.")
            .MaximumLength(150).WithMessage("عنوان نمایشی نمی‌تواند بیشتر از ۱۵۰ کاراکتر باشد.");

        RuleFor(x => x.ProviderType)
            .NotEmpty().WithMessage("نوع پرووایدر الزامی است.")
            .MaximumLength(50).WithMessage("نوع پرووایدر نمی‌تواند بیشتر از ۵۰ کاراکتر باشد.");
    }
}

public class UpdatePaymentGatewayValidator : AbstractValidator<UpdatePaymentGatewayDto>
{
    public UpdatePaymentGatewayValidator()
    {
        RuleFor(x => x.DisplayName)
            .NotEmpty().WithMessage("عنوان نمایشی درگاه الزامی است.")
            .MaximumLength(150).WithMessage("عنوان نمایشی نمی‌تواند بیشتر از ۱۵۰ کاراکتر باشد.");

        RuleFor(x => x.ProviderType)
            .NotEmpty().WithMessage("نوع پرووایدر الزامی است.")
            .MaximumLength(50).WithMessage("نوع پرووایدر نمی‌تواند بیشتر از ۵۰ کاراکتر باشد.");
    }
}
