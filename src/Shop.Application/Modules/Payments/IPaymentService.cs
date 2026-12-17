using Shop.Application.Common;

namespace Shop.Application.Modules.Payments;

public interface IPaymentService
{
    Task<Result<PaymentInitiationResponseDto>> InitiatePaymentAsync(Guid orderId, InitiatePaymentRequestDto request, CancellationToken cancellationToken = default);
    Task<Result<PaymentVerificationResponseDto>> ProcessCallbackAsync(string? providerName, PaymentCallbackRequestDto request, CancellationToken cancellationToken = default);
    Task<Result<PaymentDto>> GetPaymentByIdAsync(Guid paymentId, CancellationToken cancellationToken = default);
    Task<Result<PaymentDto>> GetPaymentByOrderIdAsync(Guid orderId, CancellationToken cancellationToken = default);
    Task<Result<PaymentDto>> GetPaymentByTrackingNumberAsync(string trackingNumber, CancellationToken cancellationToken = default);
    Task<Result<PagedList<PaymentSummaryDto>>> GetPaymentsAsync(
        int pageNumber = 1,
        int pageSize = 20,
        string? search = null,
        Shop.Domain.Modules.Payments.PaymentStatus? status = null,
        string? provider = null,
        CancellationToken cancellationToken = default);
    Task<Result<PaymentRefundResponseDto>> RefundOrderPaymentAsync(Guid orderId, RefundPaymentRequestDto request, CancellationToken cancellationToken = default);
    Task<Result<PaymentRefundResponseDto>> RefundPaymentAsync(Guid paymentId, RefundPaymentRequestDto request, CancellationToken cancellationToken = default);
    Task<Result<IReadOnlyList<PaymentProviderDto>>> GetAvailableProvidersAsync(CancellationToken cancellationToken = default);

    // Gateway management
    Task<Result<IReadOnlyList<PaymentGatewayDto>>> GetGatewaysAsync(bool onlyActive = false, CancellationToken cancellationToken = default);
    Task<Result<PaymentGatewayDto>> GetGatewayByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Result<PaymentGatewayDto>> CreateGatewayAsync(CreatePaymentGatewayDto request, CancellationToken cancellationToken = default);
    Task<Result<PaymentGatewayDto>> UpdateGatewayAsync(Guid id, UpdatePaymentGatewayDto request, CancellationToken cancellationToken = default);
    Task<Result<bool>> DeleteGatewayAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Result<bool>> ToggleGatewayStatusAsync(Guid id, CancellationToken cancellationToken = default);
}
