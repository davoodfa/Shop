using FluentValidation;

namespace Shop.Application.Modules.Pricing;

public class CreateTaxRuleValidator : AbstractValidator<CreateTaxRuleRequestDto>
{
    public CreateTaxRuleValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Tax rule name is required.")
            .MaximumLength(100);

        RuleFor(x => x.RatePercentage)
            .InclusiveBetween(0m, 100m)
            .WithMessage("Tax rate percentage must be between 0 and 100.");
    }
}

public class UpdateTaxRuleValidator : AbstractValidator<UpdateTaxRuleRequestDto>
{
    public UpdateTaxRuleValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Tax rule name is required.")
            .MaximumLength(100);

        RuleFor(x => x.RatePercentage)
            .InclusiveBetween(0m, 100m)
            .WithMessage("Tax rate percentage must be between 0 and 100.");
    }
}

public class CreatePriceRuleValidator : AbstractValidator<CreatePriceRuleRequestDto>
{
    public CreatePriceRuleValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Price rule name is required.")
            .MaximumLength(150);

        RuleFor(x => x.DiscountValue)
            .GreaterThanOrEqualTo(0m)
            .WithMessage("Discount value must be greater than or equal to zero.");

        RuleFor(x => x.SpecialPrice)
            .GreaterThanOrEqualTo(0m)
            .When(x => x.SpecialPrice.HasValue)
            .WithMessage("Special price must be greater than or equal to zero.");

        RuleFor(x => x)
            .Must(x => !x.StartDateUtc.HasValue || !x.EndDateUtc.HasValue || x.StartDateUtc.Value <= x.EndDateUtc.Value)
            .WithMessage("Start date cannot be after end date.");
    }
}

public class UpdatePriceRuleValidator : AbstractValidator<UpdatePriceRuleRequestDto>
{
    public UpdatePriceRuleValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Price rule name is required.")
            .MaximumLength(150);

        RuleFor(x => x.DiscountValue)
            .GreaterThanOrEqualTo(0m)
            .WithMessage("Discount value must be greater than or equal to zero.");

        RuleFor(x => x.SpecialPrice)
            .GreaterThanOrEqualTo(0m)
            .When(x => x.SpecialPrice.HasValue)
            .WithMessage("Special price must be greater than or equal to zero.");

        RuleFor(x => x)
            .Must(x => !x.StartDateUtc.HasValue || !x.EndDateUtc.HasValue || x.StartDateUtc.Value <= x.EndDateUtc.Value)
            .WithMessage("Start date cannot be after end date.");
    }
}
