using FluentValidation;

namespace Shop.Application.Modules.Cart;

public class AddItemToCartValidator : AbstractValidator<AddItemToCartRequestDto>
{
    public AddItemToCartValidator()
    {
        RuleFor(x => x.ProductVariantId)
            .NotEmpty().WithMessage("Product variant ID is required.");

        RuleFor(x => x.Quantity)
            .GreaterThan(0).WithMessage("Quantity must be greater than zero.");
    }
}

public class UpdateCartItemQuantityValidator : AbstractValidator<UpdateCartItemQuantityRequestDto>
{
    public UpdateCartItemQuantityValidator()
    {
        RuleFor(x => x.Quantity)
            .GreaterThanOrEqualTo(0).WithMessage("Quantity must be greater than or equal to zero.");
    }
}

public class ApplyCouponValidator : AbstractValidator<ApplyCouponRequestDto>
{
    public ApplyCouponValidator()
    {
        RuleFor(x => x.CouponCode)
            .NotEmpty().WithMessage("Coupon code is required.")
            .MaximumLength(50);
    }
}
