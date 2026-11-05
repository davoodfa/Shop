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

public class CreateShippingZoneValidator : AbstractValidator<CreateShippingZoneRequestDto>
{
    public CreateShippingZoneValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Zone name is required.")
            .MaximumLength(100);
    }
}

public class UpdateShippingZoneValidator : AbstractValidator<UpdateShippingZoneRequestDto>
{
    public UpdateShippingZoneValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Zone name is required.")
            .MaximumLength(100);
    }
}

public class CreateShippingRateValidator : AbstractValidator<CreateShippingRateRequestDto>
{
    public CreateShippingRateValidator()
    {
        RuleFor(x => x.RateName)
            .NotEmpty().WithMessage("Rate name is required.")
            .MaximumLength(100);

        RuleFor(x => x.BaseRate)
            .GreaterThanOrEqualTo(0).WithMessage("Base rate cannot be negative.");

        RuleFor(x => x.PerKgRate)
            .GreaterThanOrEqualTo(0).WithMessage("Per kg rate cannot be negative.");
    }
}

public class UpdateShippingRateValidator : AbstractValidator<UpdateShippingRateRequestDto>
{
    public UpdateShippingRateValidator()
    {
        RuleFor(x => x.RateName)
            .NotEmpty().WithMessage("Rate name is required.")
            .MaximumLength(100);

        RuleFor(x => x.BaseRate)
            .GreaterThanOrEqualTo(0).WithMessage("Base rate cannot be negative.");

        RuleFor(x => x.PerKgRate)
            .GreaterThanOrEqualTo(0).WithMessage("Per kg rate cannot be negative.");
    }
}

public class CreateShipmentValidator : AbstractValidator<CreateShipmentRequestDto>
{
    public CreateShipmentValidator()
    {
        RuleFor(x => x.Carrier)
            .NotEmpty().WithMessage("Carrier name is required.")
            .MaximumLength(100);

        RuleFor(x => x.TrackingNumber)
            .NotEmpty().WithMessage("Tracking number is required.")
            .MaximumLength(100);
    }
}
