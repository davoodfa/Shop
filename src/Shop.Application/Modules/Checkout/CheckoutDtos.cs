using Shop.Application.Common;
using Shop.Application.Modules.Orders;
using Shop.Domain.Modules.Orders;

namespace Shop.Application.Modules.Checkout;

public record CheckoutEstimateRequestDto(
    Guid? GuestId = null,
    Guid? ShippingMethodId = null,
    AddressDto? ShippingAddress = null);

public record CheckoutEstimateDto(
    decimal Subtotal,
    decimal DiscountAmount,
    string? CouponCode,
    decimal ShippingFee,
    decimal TaxAmount,
    decimal TotalAmount,
    string Currency,
    IReadOnlyList<CheckoutItemEstimateDto> Items,
    bool CanProceedToOrder,
    IReadOnlyList<string> BlockingIssues);

public record CheckoutItemEstimateDto(
    Guid ProductVariantId,
    string ProductName,
    string Sku,
    decimal UnitPrice,
    int Quantity,
    decimal LineTotal,
    bool IsAvailable,
    int AvailableStock);

public record CreateOrderRequestDto(
    Guid? GuestId,
    string CustomerEmail,
    string? CustomerPhone,
    AddressDto ShippingAddress,
    AddressDto? BillingAddress,
    Guid ShippingMethodId,
    string? Notes = null,
    string? IdempotencyKey = null);

public record OrderConfirmationDto(
    Guid OrderId,
    string OrderNumber,
    OrderStatus Status,
    decimal TotalAmount,
    string Currency,
    DateTime CreatedAtUtc);

public interface ICheckoutService
{
    Task<Result<CheckoutEstimateDto>> EstimateCheckoutAsync(Guid? customerId, CheckoutEstimateRequestDto request, CancellationToken cancellationToken = default);
    Task<Result<OrderConfirmationDto>> CreateOrderFromCartAsync(Guid? customerId, CreateOrderRequestDto request, CancellationToken cancellationToken = default);
}
