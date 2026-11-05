using FluentValidation;

namespace Shop.Application.Modules.Shipping;

public class CreateShippingMethodValidator : AbstractValidator<CreateShippingMethodRequestDto>
{
    public CreateShippingMethodValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Shipping method name is required.")
            .MaximumLength(100);

        RuleFor(x => x.Cost)
            .GreaterThanOrEqualTo(0).WithMessage("Shipping cost must be greater than or equal to zero.");

        RuleFor(x => x.EstimatedDays)
            .GreaterThan(0).WithMessage("Estimated days must be greater than zero.");
    }
}

public class UpdateShippingMethodValidator : AbstractValidator<UpdateShippingMethodRequestDto>
{
    public UpdateShippingMethodValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Shipping method name is required.")
            .MaximumLength(100);

        RuleFor(x => x.Cost)
            .GreaterThanOrEqualTo(0).WithMessage("Shipping cost must be greater than or equal to zero.");

        RuleFor(x => x.EstimatedDays)
            .GreaterThan(0).WithMessage("Estimated days must be greater than zero.");
    }
}
