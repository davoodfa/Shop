using System.Text.Json.Serialization;
using Shop.Application.Common;
using Shop.Domain.Modules.Orders;
using Shop.Domain.Modules.Payments;

namespace Shop.Application.Modules.Orders;

public class AddressDto
{
    private string _fullName = string.Empty;
    private string _firstName = string.Empty;
    private string _lastName = string.Empty;
    private string _streetLine1 = string.Empty;
    private string? _streetLine2;
    private string _city = string.Empty;
    private string? _stateOrProvince;
    private string _postalCode = string.Empty;
    private string _country = "ایران";
    private string _phoneNumber = string.Empty;

    public string FullName
    {
        get
        {
            if (!string.IsNullOrWhiteSpace(_fullName)) return _fullName;
            var combined = $"{_firstName} {_lastName}".Trim();
            return !string.IsNullOrWhiteSpace(combined) ? combined : string.Empty;
        }
        set
        {
            _fullName = value ?? string.Empty;
            if (string.IsNullOrWhiteSpace(_firstName) && string.IsNullOrWhiteSpace(_lastName) && !string.IsNullOrWhiteSpace(_fullName))
            {
                var parts = _fullName.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
                _firstName = parts.Length > 0 ? parts[0] : string.Empty;
                _lastName = parts.Length > 1 ? parts[1] : string.Empty;
            }
        }
    }

    public string FirstName
    {
        get
        {
            if (!string.IsNullOrWhiteSpace(_firstName)) return _firstName;
            var parts = FullName.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
            return parts.Length > 0 ? parts[0] : string.Empty;
        }
        set
        {
            _firstName = value ?? string.Empty;
            if (string.IsNullOrWhiteSpace(_fullName) && (!string.IsNullOrWhiteSpace(_firstName) || !string.IsNullOrWhiteSpace(_lastName)))
            {
                _fullName = $"{_firstName} {_lastName}".Trim();
            }
        }
    }

    public string LastName
    {
        get
        {
            if (!string.IsNullOrWhiteSpace(_lastName)) return _lastName;
            var parts = FullName.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
            return parts.Length > 1 ? parts[1] : string.Empty;
        }
        set
        {
            _lastName = value ?? string.Empty;
            if (string.IsNullOrWhiteSpace(_fullName) && (!string.IsNullOrWhiteSpace(_firstName) || !string.IsNullOrWhiteSpace(_lastName)))
            {
                _fullName = $"{_firstName} {_lastName}".Trim();
            }
        }
    }

    public string StreetLine1
    {
        get => _streetLine1;
        set => _streetLine1 = value ?? string.Empty;
    }

    public string StreetAddress
    {
        get => _streetLine1;
        set => _streetLine1 = value ?? string.Empty;
    }

    public string? StreetLine2
    {
        get => _streetLine2;
        set => _streetLine2 = value;
    }

    public string? Unit
    {
        get => _streetLine2;
        set => _streetLine2 = value;
    }

    public string City
    {
        get => _city;
        set => _city = value ?? string.Empty;
    }

    public string? StateOrProvince
    {
        get => _stateOrProvince;
        set => _stateOrProvince = value;
    }

    public string? Province
    {
        get => _stateOrProvince ?? _city;
        set => _stateOrProvince = value;
    }

    public string PostalCode
    {
        get => _postalCode;
        set => _postalCode = value ?? string.Empty;
    }

    public string Country
    {
        get => _country;
        set => _country = value ?? string.Empty;
    }

    public string PhoneNumber
    {
        get => _phoneNumber;
        set => _phoneNumber = value ?? string.Empty;
    }

    [JsonConstructor]
    public AddressDto() { }

    public AddressDto(
        string FullName,
        string StreetLine1,
        string City,
        string PostalCode,
        string Country,
        string PhoneNumber,
        string? StreetLine2 = null,
        string? StateOrProvince = null)
    {
        this.FullName = FullName;
        this.StreetLine1 = StreetLine1;
        this.City = City;
        this.PostalCode = PostalCode;
        this.Country = Country;
        this.PhoneNumber = PhoneNumber;
        this.StreetLine2 = StreetLine2;
        this.StateOrProvince = StateOrProvince;
    }
}

public record OrderSummaryDto(
    Guid Id,
    string OrderNumber,
    string CustomerEmail,
    OrderStatus Status,
    decimal TotalAmount,
    string Currency,
    int ItemsCount,
    DateTime CreatedAtUtc);

public record OrderDetailDto(
    Guid Id,
    string OrderNumber,
    Guid? CustomerId,
    string CustomerEmail,
    string? CustomerPhone,
    OrderStatus Status,
    AddressDto ShippingAddress,
    AddressDto? BillingAddress,
    string ShippingMethodName,
    decimal ShippingFee,
    decimal Subtotal,
    decimal DiscountAmount,
    string? CouponCode,
    decimal TaxAmount,
    decimal TotalAmount,
    string Currency,
    string? Notes,
    DateTime CreatedAtUtc,
    IReadOnlyList<OrderItemDto> Items,
    IReadOnlyList<OrderStatusHistoryDto> StatusHistory,
    OrderCancellationDto? Cancellation = null,
    IReadOnlyList<OrderNoteDto>? OrderNotes = null,
    string? ShippingCarrier = null,
    string? TrackingNumber = null,
    string? TrackingUrl = null,
    PaymentStatus? PaymentStatus = null);

public record OrderCancellationDto(
    string Reason,
    DateTime CancelledAtUtc,
    string? CancelledBy,
    bool RefundRequired);

public record OrderNoteDto(
    Guid Id,
    Guid OrderId,
    string Note,
    bool IsCustomerVisible,
    DateTime CreatedAtUtc,
    string? CreatedBy);

public record AddOrderNoteRequestDto(
    string Note,
    bool IsCustomerVisible = true);

public record OrderItemDto(
    Guid Id,
    Guid ProductVariantId,
    Guid ProductId,
    string ProductName,
    string VariantSku,
    decimal UnitPrice,
    decimal DiscountAmount,
    int Quantity,
    decimal TotalPrice);

public record OrderStatusHistoryDto(
    Guid Id,
    OrderStatus? PreviousStatus,
    OrderStatus NewStatus,
    string? Comment,
    DateTime CreatedAtUtc,
    string? CreatedBy);

public record OrderQueryFilter(
    string? Search = null,
    OrderStatus? Status = null,
    DateTime? FromDateUtc = null,
    DateTime? ToDateUtc = null,
    int PageNumber = 1,
    int PageSize = 20);

public record CancelOrderRequestDto(string Reason);
public record UpdateOrderStatusRequestDto(OrderStatus Status, string? Comment = null);

public interface IOrderService
{
    Task<Result<PagedList<OrderSummaryDto>>> GetOrdersAsync(OrderQueryFilter filter, CancellationToken cancellationToken = default);
    Task<Result<PagedList<OrderSummaryDto>>> GetCustomerOrdersAsync(Guid customerId, int pageNumber = 1, int pageSize = 20, CancellationToken cancellationToken = default);
    Task<Result<OrderDetailDto>> GetOrderByIdAsync(Guid orderId, CancellationToken cancellationToken = default);
    Task<Result<OrderDetailDto>> GetOrderByNumberAsync(string orderNumber, CancellationToken cancellationToken = default);
    Task<Result> CancelOrderAsync(Guid orderId, CancelOrderRequestDto request, CancellationToken cancellationToken = default);
    Task<Result> UpdateOrderStatusAsync(Guid orderId, OrderStatus newStatus, string? comment = null, CancellationToken cancellationToken = default);
    Task<Result<OrderNoteDto>> AddOrderNoteAsync(Guid orderId, AddOrderNoteRequestDto request, CancellationToken cancellationToken = default);
    Task<Result<IReadOnlyList<OrderNoteDto>>> GetOrderNotesAsync(Guid orderId, bool includeInternal = false, CancellationToken cancellationToken = default);
}
