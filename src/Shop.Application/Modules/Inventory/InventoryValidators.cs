using FluentValidation;

namespace Shop.Application.Modules.Inventory;

public class CreateWarehouseValidator : AbstractValidator<CreateWarehouseRequestDto>
{
    public CreateWarehouseValidator()
    {
        RuleFor(x => x.Code)
            .NotEmpty().WithMessage("Warehouse code is required.")
            .MaximumLength(50);

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Warehouse name is required.")
            .MaximumLength(150);
    }
}

public class UpdateWarehouseValidator : AbstractValidator<UpdateWarehouseRequestDto>
{
    public UpdateWarehouseValidator()
    {
        RuleFor(x => x.Code)
            .NotEmpty().WithMessage("Warehouse code is required.")
            .MaximumLength(50);

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Warehouse name is required.")
            .MaximumLength(150);
    }
}

public class StockAdjustmentValidator : AbstractValidator<StockAdjustmentRequestDto>
{
    public StockAdjustmentValidator()
    {
        RuleFor(x => x)
            .Must(x => x.NewQuantityOnHand.HasValue || x.QuantityDelta.HasValue)
            .WithMessage("Either new quantity on hand or quantity delta must be provided.");

        When(x => x.NewQuantityOnHand.HasValue && !x.AllowNegative, () =>
        {
            RuleFor(x => x.NewQuantityOnHand!.Value)
                .GreaterThanOrEqualTo(0).WithMessage("New quantity on hand must be greater than or equal to zero.");
        });

        RuleFor(x => x.Reason)
            .NotEmpty().WithMessage("Reason for adjustment is required.")
            .MaximumLength(500);
    }
}

public class StockReceiveValidator : AbstractValidator<StockReceiveRequestDto>
{
    public StockReceiveValidator()
    {
        RuleFor(x => x.Quantity)
            .GreaterThan(0).WithMessage("Received quantity must be greater than zero.");

        RuleFor(x => x.Reason)
            .NotEmpty().WithMessage("Reason for receiving stock is required.")
            .MaximumLength(500);
    }
}

public class StockReservationValidator : AbstractValidator<StockReservationRequestDto>
{
    public StockReservationValidator()
    {
        RuleFor(x => x.ProductVariantId)
            .NotEmpty().WithMessage("Product variant ID is required.");

        RuleFor(x => x.Quantity)
            .GreaterThan(0).WithMessage("Reservation quantity must be greater than zero.");

        RuleFor(x => x.ExpiryMinutes)
            .InclusiveBetween(1, 1440).WithMessage("Expiry minutes must be between 1 and 1440 (24 hours).");
    }
}

public class StockMovementValidator : AbstractValidator<StockMovementRequestDto>
{
    public StockMovementValidator()
    {
        RuleFor(x => x.ProductVariantId)
            .NotEmpty().WithMessage("Product variant ID is required.");

        RuleFor(x => x.SourceWarehouseId)
            .NotEmpty().WithMessage("Source warehouse ID is required.");

        RuleFor(x => x.DestinationWarehouseId)
            .NotEmpty().WithMessage("Destination warehouse ID is required.")
            .NotEqual(x => x.SourceWarehouseId).WithMessage("Source and destination warehouses cannot be the same.");

        RuleFor(x => x.Quantity)
            .GreaterThan(0).WithMessage("Movement quantity must be greater than zero.");

        RuleFor(x => x.ReferenceNumber)
            .NotEmpty().WithMessage("Reference number is required.")
            .MaximumLength(100);
    }
}
