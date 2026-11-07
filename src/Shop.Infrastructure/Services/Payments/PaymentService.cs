using Microsoft.EntityFrameworkCore;
using Shop.Application.Common;
using Shop.Application.Modules.Inventory;
using Shop.Application.Modules.Payments;
using Shop.Domain.Modules.Orders;
using Shop.Domain.Modules.Payments;
using Shop.Infrastructure.Persistence;

namespace Shop.Infrastructure.Services.Payments;

public class PaymentService : IPaymentService
{
    private readonly ShopDbContext _context;
    private readonly IPaymentProviderFactory _providerFactory;
    private readonly IInventoryService _inventoryService;
    private readonly ICurrentUserService _currentUserService;

    public PaymentService(
        ShopDbContext context,
        IPaymentProviderFactory providerFactory,
        IInventoryService inventoryService,
        ICurrentUserService currentUserService)
    {
        _context = context;
        _providerFactory = providerFactory;
        _inventoryService = inventoryService;
        _currentUserService = currentUserService;
    }

    public async Task<Result<PaymentInitiationResponseDto>> InitiatePaymentAsync(
        Guid orderId,
        InitiatePaymentRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var order = await _context.Orders
            .FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken);

        if (order is null)
        {
            return Error.NotFound("Order.NotFound", $"Order '{orderId}' was not found.");
        }

        // Security check: Customer can only initiate payment for their own order (or admin)
        var currentUserId = _currentUserService.UserId;
        if (order.CustomerId.HasValue && currentUserId.HasValue && order.CustomerId.Value != currentUserId.Value && !_currentUserService.IsInRole("SuperAdmin"))
        {
            return Error.Forbidden("Order.Forbidden", "You do not have access to pay for this order.");
        }

        // Prevent double payment
        if (order.Status == OrderStatus.Paid || order.Status == OrderStatus.Processing || order.Status == OrderStatus.Shipped || order.Status == OrderStatus.Delivered)
        {
            return Error.Conflict("Payment.AlreadyPaid", $"Order '{order.OrderNumber}' has already been paid.");
        }

        if (order.Status == OrderStatus.Cancelled || order.Status == OrderStatus.Refunded)
        {
            return Error.Validation("Payment.OrderClosed", $"Cannot initiate payment for an order in status '{order.Status}'.");
        }

        var providerResult = _providerFactory.GetProvider(request.ProviderName);
        if (providerResult.IsFailure)
        {
            return Result.Failure<PaymentInitiationResponseDto>(providerResult.Error);
        }
        var provider = providerResult.Value;

        // Check if there is an existing pending payment for this order or create a new one
        var payment = await _context.Payments
            .Include(p => p.Attempts)
            .Include(p => p.Transactions)
            .FirstOrDefaultAsync(p => p.OrderId == order.Id && p.Status == PaymentStatus.Pending, cancellationToken);

        var trackingNumber = $"PAY-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}";

        if (payment is null)
        {
            payment = Payment.Create(
                orderId: order.Id,
                orderNumber: order.OrderNumber,
                amount: order.TotalAmount,
                currency: order.Currency,
                providerName: provider.ProviderName,
                trackingNumber: trackingNumber);

            _context.Payments.Add(payment);
        }

        var callbackUrl = request.CallbackUrl ?? $"/api/v1/storefront/payments/callback/{provider.ProviderName}";

        var initiationResult = await provider.InitiatePaymentAsync(new ProviderPaymentInitiationRequest(
            PaymentId: payment.Id,
            TrackingNumber: payment.TrackingNumber,
            OrderNumber: order.OrderNumber,
            Amount: payment.Amount,
            Currency: payment.Currency,
            CustomerEmail: order.CustomerEmail,
            CustomerPhone: order.CustomerPhone,
            CallbackUrl: callbackUrl,
            Description: $"Payment for order {order.OrderNumber}"), cancellationToken);

        if (initiationResult.IsFailure)
        {
            payment.RecordTransaction(
                PaymentTransactionType.Initiation,
                PaymentTransactionStatus.Failed,
                payment.Amount,
                errorMessage: initiationResult.Error.Description);

            await _context.SaveChangesAsync(cancellationToken);
            return Result.Failure<PaymentInitiationResponseDto>(initiationResult.Error);
        }

        var initData = initiationResult.Value;
        payment.AddAttempt(provider.ProviderName, payment.Amount, initData.Authority, initData.RedirectUrl);
        payment.RecordTransaction(
            PaymentTransactionType.Initiation,
            PaymentTransactionStatus.Success,
            payment.Amount,
            providerTransactionId: initData.ProviderTransactionId,
            referenceNumber: initData.Authority);

        await _context.SaveChangesAsync(cancellationToken);

        return new PaymentInitiationResponseDto(
            PaymentId: payment.Id,
            TrackingNumber: payment.TrackingNumber,
            ProviderName: provider.ProviderName,
            Authority: initData.Authority,
            RedirectUrl: initData.RedirectUrl);
    }

    public async Task<Result<PaymentVerificationResponseDto>> ProcessCallbackAsync(
        string? providerName,
        PaymentCallbackRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Authority))
        {
            return Error.Validation("Payment.AuthorityRequired", "Gateway authority or token is missing from callback.");
        }

        // Find payment by authority token or within attempts
        var payment = await _context.Payments
            .Include(p => p.Attempts)
            .Include(p => p.Transactions)
            .FirstOrDefaultAsync(p => p.AuthorityToken == request.Authority ||
                                      p.Attempts.Any(a => a.Authority == request.Authority), cancellationToken);

        if (payment is null)
        {
            return Error.NotFound("Payment.NotFound", $"No payment found matching authority '{request.Authority}'.");
        }

        // 1. Idempotency Check: If already succeeded, return existing success response safely!
        if (payment.Status == PaymentStatus.Succeeded)
        {
            return new PaymentVerificationResponseDto(
                IsSuccess: true,
                PaymentId: payment.Id,
                TrackingNumber: payment.TrackingNumber,
                Status: payment.Status,
                OrderNumber: payment.OrderNumber,
                ReferenceNumber: payment.ReferenceNumber,
                MaskedCardNumber: payment.MaskedCardNumber,
                ErrorMessage: null);
        }

        // 2. Resolve Provider (fallback to payment's chosen provider if not passed in route)
        var effectiveProvider = !string.IsNullOrWhiteSpace(providerName) ? providerName : payment.ProviderName;
        var providerResult = _providerFactory.GetProvider(effectiveProvider);
        if (providerResult.IsFailure)
        {
            return Result.Failure<PaymentVerificationResponseDto>(providerResult.Error);
        }
        var provider = providerResult.Value;

        // 3. Server-to-server verification
        var verifyResult = await provider.VerifyPaymentAsync(new ProviderPaymentVerificationRequest(
            PaymentId: payment.Id,
            TrackingNumber: payment.TrackingNumber,
            ExpectedAmount: payment.Amount,
            Currency: payment.Currency,
            Authority: request.Authority,
            ProviderTransactionId: request.ReferenceId,
            Status: request.Status,
            CallbackParameters: request.AdditionalData), cancellationToken);

        var order = await _context.Orders.FirstOrDefaultAsync(o => o.Id == payment.OrderId, cancellationToken);
        if (order is null)
        {
            return Error.NotFound("Order.NotFound", $"Associated order '{payment.OrderId}' was not found.");
        }

        if (verifyResult.IsFailure)
        {
            payment.MarkAsFailed(verifyResult.Error.Description);
            payment.RecordTransaction(
                PaymentTransactionType.Verification,
                PaymentTransactionStatus.Failed,
                payment.Amount,
                errorMessage: verifyResult.Error.Description);

            await _context.SaveChangesAsync(cancellationToken);

            return new PaymentVerificationResponseDto(
                IsSuccess: false,
                PaymentId: payment.Id,
                TrackingNumber: payment.TrackingNumber,
                Status: payment.Status,
                OrderNumber: payment.OrderNumber,
                ReferenceNumber: null,
                MaskedCardNumber: null,
                ErrorMessage: verifyResult.Error.Description);
        }

        var verifyData = verifyResult.Value;
        if (!verifyData.IsSuccess)
        {
            var failReason = verifyData.ErrorMessage ?? "Payment verification was declined or failed.";
            payment.MarkAsFailed(failReason);
            payment.RecordTransaction(
                PaymentTransactionType.Verification,
                PaymentTransactionStatus.Failed,
                payment.Amount,
                providerTransactionId: verifyData.ProviderTransactionId,
                errorMessage: failReason);

            await _context.SaveChangesAsync(cancellationToken);

            return new PaymentVerificationResponseDto(
                IsSuccess: false,
                PaymentId: payment.Id,
                TrackingNumber: payment.TrackingNumber,
                Status: payment.Status,
                OrderNumber: payment.OrderNumber,
                ReferenceNumber: null,
                MaskedCardNumber: null,
                ErrorMessage: failReason);
        }

        // 4. Verification Succeeded!
        payment.MarkAsSucceeded(
            referenceNumber: verifyData.ReferenceNumber!,
            maskedCardNumber: verifyData.MaskedCardNumber,
            cardHolderName: verifyData.CardHolderName,
            authority: request.Authority);

        payment.RecordTransaction(
            PaymentTransactionType.Verification,
            PaymentTransactionStatus.Success,
            payment.Amount,
            providerTransactionId: verifyData.ProviderTransactionId,
            referenceNumber: verifyData.ReferenceNumber,
            rawResponse: verifyData.RawResponse);

        // Transition Order to Paid
        order.MarkAsPaid(verifyData.ReferenceNumber, $"Gateway: {provider.DisplayName}");

        // Commit stock reservations in inventory ledger!
        var orderRefId = order.Id.ToString();
        var reservations = await _context.StockReservations
            .Where(r => r.ReferenceType == "Order" && r.ReferenceId == orderRefId && r.Status == Shop.Domain.Modules.Inventory.StockReservationStatus.Active)
            .ToListAsync(cancellationToken);

        foreach (var res in reservations)
        {
            await _inventoryService.CommitReservationAsync(res.Id, cancellationToken);
        }

        await _context.SaveChangesAsync(cancellationToken);

        return new PaymentVerificationResponseDto(
            IsSuccess: true,
            PaymentId: payment.Id,
            TrackingNumber: payment.TrackingNumber,
            Status: payment.Status,
            OrderNumber: payment.OrderNumber,
            ReferenceNumber: payment.ReferenceNumber,
            MaskedCardNumber: payment.MaskedCardNumber,
            ErrorMessage: null);
    }

    public async Task<Result<PaymentDto>> GetPaymentByIdAsync(Guid paymentId, CancellationToken cancellationToken = default)
    {
        var payment = await _context.Payments
            .Include(p => p.Attempts)
            .Include(p => p.Transactions)
            .FirstOrDefaultAsync(p => p.Id == paymentId, cancellationToken);

        if (payment is null)
        {
            return Error.NotFound("Payment.NotFound", $"Payment '{paymentId}' was not found.");
        }

        return MapToDto(payment);
    }

    public async Task<Result<PaymentDto>> GetPaymentByOrderIdAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        var payment = await _context.Payments
            .Include(p => p.Attempts)
            .Include(p => p.Transactions)
            .OrderByDescending(p => p.CreatedAtUtc)
            .FirstOrDefaultAsync(p => p.OrderId == orderId, cancellationToken);

        if (payment is null)
        {
            return Error.NotFound("Payment.NotFound", $"No payment found for order '{orderId}'.");
        }

        return MapToDto(payment);
    }

    public async Task<Result<PaymentDto>> GetPaymentByTrackingNumberAsync(string trackingNumber, CancellationToken cancellationToken = default)
    {
        var payment = await _context.Payments
            .Include(p => p.Attempts)
            .Include(p => p.Transactions)
            .FirstOrDefaultAsync(p => p.TrackingNumber == trackingNumber, cancellationToken);

        if (payment is null)
        {
            return Error.NotFound("Payment.NotFound", $"Payment with tracking number '{trackingNumber}' was not found.");
        }

        return MapToDto(payment);
    }

    public async Task<Result<PagedList<PaymentSummaryDto>>> GetPaymentsAsync(
        int pageNumber = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Payments
            .AsNoTracking()
            .OrderByDescending(p => p.CreatedAtUtc);

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(p => new PaymentSummaryDto(
                p.Id,
                p.OrderId,
                p.OrderNumber,
                p.Amount,
                p.AmountRefunded,
                p.Currency,
                p.Status,
                p.ProviderName,
                p.TrackingNumber,
                p.ReferenceNumber,
                p.PaidAtUtc,
                p.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        return new PagedList<PaymentSummaryDto>(items, totalCount, pageNumber, pageSize);
    }

    public async Task<Result<PaymentRefundResponseDto>> RefundOrderPaymentAsync(
        Guid orderId,
        RefundPaymentRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var order = await _context.Orders.FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken);
        if (order is null)
        {
            return Error.NotFound("Order.NotFound", $"Order '{orderId}' was not found.");
        }

        var payment = await _context.Payments
            .Include(p => p.Transactions)
            .FirstOrDefaultAsync(p => p.OrderId == orderId && (p.Status == PaymentStatus.Succeeded || p.Status == PaymentStatus.PartiallyRefunded), cancellationToken);

        if (payment is null)
        {
            return Error.Validation("Payment.NotRefundable", "No successful payment found to refund for this order.");
        }

        var providerResult = _providerFactory.GetProvider(payment.ProviderName);
        if (providerResult.IsFailure)
        {
            return Result.Failure<PaymentRefundResponseDto>(providerResult.Error);
        }
        var provider = providerResult.Value;

        var refundResult = await provider.RefundPaymentAsync(new ProviderPaymentRefundRequest(
            PaymentId: payment.Id,
            TrackingNumber: payment.TrackingNumber,
            RefundAmount: request.Amount,
            Currency: payment.Currency,
            ReferenceNumber: payment.ReferenceNumber,
            Reason: request.Reason), cancellationToken);

        if (refundResult.IsFailure)
        {
            return Result.Failure<PaymentRefundResponseDto>(refundResult.Error);
        }

        payment.ProcessRefund(request.Amount, refundResult.Value.RefundReferenceNumber, request.Reason);

        if (payment.Status == PaymentStatus.Refunded)
        {
            order.MarkAsRefunded(request.Reason, _currentUserService.UserId?.ToString());
        }

        await _context.SaveChangesAsync(cancellationToken);

        return new PaymentRefundResponseDto(
            IsSuccess: true,
            RefundedAmount: request.Amount,
            RefundReferenceNumber: refundResult.Value.RefundReferenceNumber,
            ErrorMessage: null);
    }

    public Task<Result<IReadOnlyList<PaymentProviderDto>>> GetAvailableProvidersAsync(CancellationToken cancellationToken = default)
    {
        var providers = _providerFactory.GetAvailableProviders();
        return Task.FromResult(Result.Success(providers));
    }

    private static PaymentDto MapToDto(Payment payment)
    {
        return new PaymentDto(
            Id: payment.Id,
            OrderId: payment.OrderId,
            OrderNumber: payment.OrderNumber,
            Amount: payment.Amount,
            AmountRefunded: payment.AmountRefunded,
            Currency: payment.Currency,
            Status: payment.Status,
            ProviderName: payment.ProviderName,
            TrackingNumber: payment.TrackingNumber,
            ReferenceNumber: payment.ReferenceNumber,
            AuthorityToken: payment.AuthorityToken,
            MaskedCardNumber: payment.MaskedCardNumber,
            CardHolderName: payment.CardHolderName,
            FailureReason: payment.FailureReason,
            PaidAtUtc: payment.PaidAtUtc,
            CreatedAtUtc: payment.CreatedAtUtc,
            Attempts: payment.Attempts.Select(a => new PaymentAttemptDto(
                a.Id,
                a.AttemptNumber,
                a.ProviderName,
                a.Authority,
                a.RedirectUrl,
                a.Amount,
                a.Status,
                a.FailureReason,
                a.CreatedAtUtc,
                a.CompletedAtUtc)).ToList(),
            Transactions: payment.Transactions.Select(t => new PaymentTransactionDto(
                t.Id,
                t.Type,
                t.Status,
                t.Amount,
                t.ProviderTransactionId,
                t.ReferenceNumber,
                t.ErrorMessage,
                t.CreatedAtUtc)).ToList());
    }
}
