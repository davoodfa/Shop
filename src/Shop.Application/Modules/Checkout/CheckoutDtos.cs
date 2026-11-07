using System.Text.Json.Serialization;
using Shop.Application.Common;
using Shop.Application.Modules.Orders;
using Shop.Domain.Modules.Orders;

namespace Shop.Application.Modules.Checkout;

public class CheckoutEstimateRequestDto
{
    public Guid? GuestId { get; set; }
    public Guid? ShippingMethodId { get; set; }
    public AddressDto? ShippingAddress { get; set; }

    public string? Country { get; set; }
    public string? Province { get; set; }
    public string? City { get; set; }
    public string? PostalCode { get; set; }

    [JsonConstructor]
    public CheckoutEstimateRequestDto() { }

    public CheckoutEstimateRequestDto(
        Guid? GuestId = null,
        Guid? ShippingMethodId = null,
        AddressDto? ShippingAddress = null)
    {
        this.GuestId = GuestId;
        this.ShippingMethodId = ShippingMethodId;
        this.ShippingAddress = ShippingAddress;
    }

    public AddressDto? ResolveShippingAddress()
    {
        if (ShippingAddress is not null) return ShippingAddress;
        if (!string.IsNullOrWhiteSpace(City) || !string.IsNullOrWhiteSpace(Province) || !string.IsNullOrWhiteSpace(PostalCode))
        {
            return new AddressDto(
                FullName: "Guest",
                StreetLine1: "Standard",
                City: City ?? "Tehran",
                PostalCode: PostalCode ?? "1000000000",
                Country: Country ?? "ایران",
                PhoneNumber: "09000000000",
                StateOrProvince: Province);
        }
        return null;
    }
}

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

public class CreateOrderRequestDto
{
    public Guid? GuestId { get; set; }
    public string? CustomerEmail { get; set; }
    public string? CustomerPhone { get; set; }
    public AddressDto ShippingAddress { get; set; } = null!;
    public AddressDto? BillingAddress { get; set; }
    public Guid ShippingMethodId { get; set; }
    public string? Notes { get; set; }
    public string? CustomerNotes { get => Notes; set => Notes = value; }
    public string? IdempotencyKey { get; set; }

    [JsonConstructor]
    public CreateOrderRequestDto() { }

    public CreateOrderRequestDto(
        Guid? GuestId,
        string? CustomerEmail,
        string? CustomerPhone,
        AddressDto ShippingAddress,
        AddressDto? BillingAddress,
        Guid ShippingMethodId,
        string? Notes = null,
        string? IdempotencyKey = null)
    {
        this.GuestId = GuestId;
        this.CustomerEmail = CustomerEmail;
        this.CustomerPhone = CustomerPhone;
        this.ShippingAddress = ShippingAddress;
        this.BillingAddress = BillingAddress;
        this.ShippingMethodId = ShippingMethodId;
        this.Notes = Notes;
        this.IdempotencyKey = IdempotencyKey;
    }
}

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
