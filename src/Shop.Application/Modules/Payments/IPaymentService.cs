using Shop.Application.Common;

namespace Shop.Application.Modules.Payments;

public interface IPaymentService
{
    Task<Result<PaymentInitiationResponseDto>> InitiatePaymentAsync(Guid orderId, InitiatePaymentRequestDto request, CancellationToken cancellationToken = default);
    Task<Result<PaymentVerificationResponseDto>> ProcessCallbackAsync(string? providerName, PaymentCallbackRequestDto request, CancellationToken cancellationToken = default);
    Task<Result<PaymentDto>> GetPaymentByIdAsync(Guid paymentId, CancellationToken cancellationToken = default);
    Task<Result<PaymentDto>> GetPaymentByOrderIdAsync(Guid orderId, CancellationToken cancellationToken = default);
    Task<Result<PaymentDto>> GetPaymentByTrackingNumberAsync(string trackingNumber, CancellationToken cancellationToken = default);
    Task<Result<PagedList<PaymentSummaryDto>>> GetPaymentsAsync(int pageNumber = 1, int pageSize = 20, CancellationToken cancellationToken = default);
    Task<Result<PaymentRefundResponseDto>> RefundOrderPaymentAsync(Guid orderId, RefundPaymentRequestDto request, CancellationToken cancellationToken = default);
    Task<Result<IReadOnlyList<PaymentProviderDto>>> GetAvailableProvidersAsync(CancellationToken cancellationToken = default);
}
