using FluentValidation;

namespace Shop.Application.Modules.Orders;

public class CancelOrderRequestValidator : AbstractValidator<CancelOrderRequestDto>
{
    public CancelOrderRequestValidator()
    {
        RuleFor(x => x.Reason)
            .NotEmpty().WithMessage("Cancellation reason is required.")
            .MaximumLength(500).WithMessage("Cancellation reason cannot exceed 500 characters.");
    }
}

public class AddOrderNoteRequestValidator : AbstractValidator<AddOrderNoteRequestDto>
{
    public AddOrderNoteRequestValidator()
    {
        RuleFor(x => x.Note)
            .NotEmpty().WithMessage("Order note cannot be empty.")
            .MaximumLength(2000).WithMessage("Order note cannot exceed 2000 characters.");
    }
}
