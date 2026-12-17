using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Shop.Application.Common;
using Shop.Application.Modules.Inventory;
using Shop.Application.Modules.Notifications;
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
    private readonly INotificationService _notificationService;
    private readonly ILogger<PaymentService> _logger;

    public PaymentService(
        ShopDbContext context,
        IPaymentProviderFactory providerFactory,
        IInventoryService inventoryService,
        ICurrentUserService currentUserService,
        INotificationService notificationService,
        ILogger<PaymentService> logger)
    {
        _context = context;
        _providerFactory = providerFactory;
        _inventoryService = inventoryService;
        _currentUserService = currentUserService;
        _notificationService = notificationService;
        _logger = logger;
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
                OrderId: payment.OrderId,
                ReferenceNumber: payment.ReferenceNumber,
                MaskedCardNumber: payment.MaskedCardNumber,
                ErrorMessage: null,
                Amount: payment.Amount,
                GatewayName: payment.ProviderName,
                GatewayDisplayName: payment.ProviderName);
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

            // Dispatch PaymentFailed Notification Event in background
            try
            {
                var phone = order.CustomerPhone ?? order.ShippingAddress?.PhoneNumber;
                if (!string.IsNullOrWhiteSpace(phone))
                {
                    var tokens = new Dictionary<string, string>
                    {
                        ["OrderNumber"] = payment.OrderNumber,
                        ["Amount"] = payment.Amount.ToString("N0")
                    };

                    await _notificationService.EnqueueNotificationAsync(
                        notificationType: "PaymentFailed",
                        recipient: phone,
                        channel: Domain.Modules.Notifications.NotificationChannel.Sms,
                        tokens: tokens,
                        language: "fa",
                        orderId: order.Id,
                        idempotencyKey: $"PaymentFailed_{payment.Id}",
                        cancellationToken: cancellationToken);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to enqueue PaymentFailed notification for payment {PaymentId}.", payment.Id);
            }

            return new PaymentVerificationResponseDto(
                IsSuccess: false,
                PaymentId: payment.Id,
                TrackingNumber: payment.TrackingNumber,
                Status: payment.Status,
                OrderNumber: payment.OrderNumber,
                OrderId: payment.OrderId,
                ReferenceNumber: null,
                MaskedCardNumber: null,
                ErrorMessage: verifyResult.Error.Description,
                Amount: payment.Amount,
                GatewayName: payment.ProviderName,
                GatewayDisplayName: provider.DisplayName);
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

            // Dispatch PaymentFailed Notification Event in background
            try
            {
                var phone = order.CustomerPhone ?? order.ShippingAddress?.PhoneNumber;
                if (!string.IsNullOrWhiteSpace(phone))
                {
                    var tokens = new Dictionary<string, string>
                    {
                        ["OrderNumber"] = payment.OrderNumber,
                        ["Amount"] = payment.Amount.ToString("N0")
                    };

                    await _notificationService.EnqueueNotificationAsync(
                        notificationType: "PaymentFailed",
                        recipient: phone,
                        channel: Domain.Modules.Notifications.NotificationChannel.Sms,
                        tokens: tokens,
                        language: "fa",
                        orderId: order.Id,
                        idempotencyKey: $"PaymentFailed_{payment.Id}",
                        cancellationToken: cancellationToken);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to enqueue PaymentFailed notification for payment {PaymentId}.", payment.Id);
            }

            return new PaymentVerificationResponseDto(
                IsSuccess: false,
                PaymentId: payment.Id,
                TrackingNumber: payment.TrackingNumber,
                Status: payment.Status,
                OrderNumber: payment.OrderNumber,
                OrderId: payment.OrderId,
                ReferenceNumber: null,
                MaskedCardNumber: null,
                ErrorMessage: failReason,
                Amount: payment.Amount,
                GatewayName: payment.ProviderName,
                GatewayDisplayName: provider.DisplayName);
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

        // Dispatch PaymentSucceeded Notification Event in background
        try
        {
            var phone = order.CustomerPhone ?? order.ShippingAddress?.PhoneNumber;
            if (!string.IsNullOrWhiteSpace(phone))
            {
                var tokens = new Dictionary<string, string>
                {
                    ["OrderNumber"] = payment.OrderNumber,
                    ["Amount"] = payment.Amount.ToString("N0"),
                    ["ReferenceNumber"] = payment.ReferenceNumber ?? ""
                };

                await _notificationService.EnqueueNotificationAsync(
                    notificationType: "PaymentSucceeded",
                    recipient: phone,
                    channel: Domain.Modules.Notifications.NotificationChannel.Sms,
                    tokens: tokens,
                    language: "fa",
                    orderId: order.Id,
                    idempotencyKey: $"PaymentSucceeded_{payment.Id}",
                    cancellationToken: cancellationToken);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to enqueue PaymentSucceeded notification for payment {PaymentId}.", payment.Id);
        }

        return new PaymentVerificationResponseDto(
            IsSuccess: true,
            PaymentId: payment.Id,
            TrackingNumber: payment.TrackingNumber,
            Status: payment.Status,
            OrderNumber: payment.OrderNumber,
            OrderId: payment.OrderId,
            ReferenceNumber: payment.ReferenceNumber,
            MaskedCardNumber: payment.MaskedCardNumber,
            ErrorMessage: null,
            Amount: payment.Amount,
            GatewayName: payment.ProviderName,
            GatewayDisplayName: provider.DisplayName);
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
        string? search = null,
        PaymentStatus? status = null,
        string? provider = null,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Payments
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(p =>
                p.OrderNumber.Contains(term) ||
                p.TrackingNumber.Contains(term) ||
                (p.ReferenceNumber != null && p.ReferenceNumber.Contains(term)) ||
                (p.MaskedCardNumber != null && p.MaskedCardNumber.Contains(term)));
        }

        if (status.HasValue)
        {
            query = query.Where(p => p.Status == status.Value);
        }

        if (!string.IsNullOrWhiteSpace(provider))
        {
            var prov = provider.Trim();
            query = query.Where(p => p.ProviderName == prov);
        }

        query = query.OrderByDescending(p => p.CreatedAtUtc);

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

        return await ProcessPaymentRefundInternalAsync(payment, order, request, cancellationToken);
    }

    public async Task<Result<PaymentRefundResponseDto>> RefundPaymentAsync(
        Guid paymentId,
        RefundPaymentRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var payment = await _context.Payments
            .Include(p => p.Transactions)
            .FirstOrDefaultAsync(p => p.Id == paymentId, cancellationToken);

        if (payment is null)
        {
            return Error.NotFound("Payment.NotFound", $"Payment '{paymentId}' was not found.");
        }

        if (payment.Status != PaymentStatus.Succeeded && payment.Status != PaymentStatus.PartiallyRefunded)
        {
            return Error.Validation("Payment.NotRefundable", "Only successful or partially refunded payments can be refunded.");
        }

        var order = await _context.Orders.FirstOrDefaultAsync(o => o.Id == payment.OrderId, cancellationToken);
        return await ProcessPaymentRefundInternalAsync(payment, order, request, cancellationToken);
    }

    private async Task<Result<PaymentRefundResponseDto>> ProcessPaymentRefundInternalAsync(
        Payment payment,
        Domain.Modules.Orders.Order? order,
        RefundPaymentRequestDto request,
        CancellationToken cancellationToken)
    {
        if (request.Amount <= 0)
        {
            return Error.Validation("Payment.InvalidAmount", "Refund amount must be greater than zero.");
        }

        var remainingRefundable = payment.Amount - payment.AmountRefunded;
        if (request.Amount > remainingRefundable)
        {
            return Error.Validation("Payment.ExcessiveRefund", $"مبلغ درخواستی برای استرداد ({request.Amount:N0}) بیشتر از مانده قابل استرداد ({remainingRefundable:N0}) است.");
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

        if (order is not null && payment.Status == PaymentStatus.Refunded)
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

    public async Task<Result<IReadOnlyList<PaymentGatewayDto>>> GetGatewaysAsync(bool onlyActive = false, CancellationToken cancellationToken = default)
    {
        var query = _context.PaymentGateways.AsNoTracking().AsQueryable();
        if (onlyActive)
        {
            query = query.Where(g => g.IsActive);
        }

        var gateways = await query
            .OrderBy(g => g.DisplayOrder)
            .ThenBy(g => g.DisplayName)
            .Select(g => new PaymentGatewayDto(
                g.Id,
                g.Name,
                g.DisplayName,
                g.Description,
                g.ProviderType,
                g.MerchantId,
                string.IsNullOrEmpty(g.ApiKey) ? null : "••••••••",
                (string?)null,
                (string?)null,
                string.IsNullOrEmpty(g.Password) ? null : "••••••••",
                g.BaseUrl,
                (string?)null,
                g.IsSandbox,
                g.IsActive,
                g.IsDefault,
                g.DisplayOrder,
                g.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        return Result.Success<IReadOnlyList<PaymentGatewayDto>>(gateways);
    }

    public async Task<Result<PaymentGatewayDto>> GetGatewayByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var gateway = await _context.PaymentGateways
            .AsNoTracking()
            .FirstOrDefaultAsync(g => g.Id == id, cancellationToken);

        if (gateway == null)
        {
            return Error.NotFound("PaymentGateway.NotFound", $"درگاه پرداخت با شناسه '{id}' یافت نشد.");
        }

        return Result.Success(MapGatewayToDto(gateway));
    }

    public async Task<Result<PaymentGatewayDto>> CreateGatewayAsync(CreatePaymentGatewayDto request, CancellationToken cancellationToken = default)
    {
        var nameNormalized = request.Name.Trim().ToLowerInvariant();
        var exists = await _context.PaymentGateways
            .AnyAsync(g => g.Name.ToLower() == nameNormalized, cancellationToken);

        if (exists)
        {
            return Error.Conflict("PaymentGateway.DuplicateName", $"درگاهی با شناسه '{request.Name}' قبلاً تعریف شده است.");
        }

        // If marked as default, unmark other defaults
        if (request.IsDefault)
        {
            var defaultGateways = await _context.PaymentGateways
                .Where(g => g.IsDefault)
                .ToListAsync(cancellationToken);

            foreach (var g in defaultGateways)
            {
                g.SetDefault(false);
            }
        }

        var entity = PaymentGateway.Create(
            name: request.Name,
            displayName: request.DisplayName,
            providerType: request.ProviderType,
            merchantId: request.MerchantId,
            description: request.Description,
            apiKey: request.ApiKey,
            terminalId: request.TerminalId,
            username: request.Username,
            password: request.Password,
            baseUrl: request.BaseUrl,
            additionalSettingsJson: request.AdditionalSettingsJson,
            isSandbox: request.IsSandbox,
            isActive: request.IsActive,
            isDefault: request.IsDefault,
            displayOrder: request.DisplayOrder);

        _context.PaymentGateways.Add(entity);
        await _context.SaveChangesAsync(cancellationToken);

        return Result.Success(MapGatewayToDto(entity));
    }

    public async Task<Result<PaymentGatewayDto>> UpdateGatewayAsync(Guid id, UpdatePaymentGatewayDto request, CancellationToken cancellationToken = default)
    {
        var gateway = await _context.PaymentGateways
            .FirstOrDefaultAsync(g => g.Id == id, cancellationToken);

        if (gateway == null)
        {
            return Error.NotFound("PaymentGateway.NotFound", $"درگاه پرداخت با شناسه '{id}' یافت نشد.");
        }

        if (request.IsDefault && !gateway.IsDefault)
        {
            var defaultGateways = await _context.PaymentGateways
                .Where(g => g.IsDefault && g.Id != id)
                .ToListAsync(cancellationToken);

            foreach (var g in defaultGateways)
            {
                g.SetDefault(false);
            }
        }

        var effectiveApiKey = string.IsNullOrWhiteSpace(request.ApiKey) || request.ApiKey.Contains('•')
            ? gateway.ApiKey
            : request.ApiKey;

        var effectivePassword = string.IsNullOrWhiteSpace(request.Password) || request.Password.Contains('•')
            ? gateway.Password
            : request.Password;
        var effectiveTerminalId = string.IsNullOrWhiteSpace(request.TerminalId) ? gateway.TerminalId : request.TerminalId;
        var effectiveUsername = string.IsNullOrWhiteSpace(request.Username) ? gateway.Username : request.Username;
        var effectiveSettings = string.IsNullOrWhiteSpace(request.AdditionalSettingsJson)
            ? gateway.AdditionalSettingsJson
            : request.AdditionalSettingsJson;

        gateway.Update(
            displayName: request.DisplayName,
            providerType: request.ProviderType,
            merchantId: request.MerchantId,
            description: request.Description,
            apiKey: effectiveApiKey,
            terminalId: effectiveTerminalId,
            username: effectiveUsername,
            password: effectivePassword,
            baseUrl: request.BaseUrl,
            additionalSettingsJson: effectiveSettings,
            isSandbox: request.IsSandbox,
            isActive: request.IsActive,
            isDefault: request.IsDefault,
            displayOrder: request.DisplayOrder);

        await _context.SaveChangesAsync(cancellationToken);
        return Result.Success(MapGatewayToDto(gateway));
    }

    public async Task<Result<bool>> DeleteGatewayAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var gateway = await _context.PaymentGateways
            .FirstOrDefaultAsync(g => g.Id == id, cancellationToken);

        if (gateway == null)
        {
            return Error.NotFound("PaymentGateway.NotFound", $"درگاه پرداخت با شناسه '{id}' یافت نشد.");
        }

        _context.PaymentGateways.Remove(gateway);
        await _context.SaveChangesAsync(cancellationToken);
        return Result.Success(true);
    }

    public async Task<Result<bool>> ToggleGatewayStatusAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var gateway = await _context.PaymentGateways
            .FirstOrDefaultAsync(g => g.Id == id, cancellationToken);

        if (gateway == null)
        {
            return Error.NotFound("PaymentGateway.NotFound", $"درگاه پرداخت با شناسه '{id}' یافت نشد.");
        }

        gateway.SetActive(!gateway.IsActive);
        await _context.SaveChangesAsync(cancellationToken);
        return Result.Success(gateway.IsActive);
    }

    private static PaymentGatewayDto MapGatewayToDto(PaymentGateway g)
    {
        return new PaymentGatewayDto(
            g.Id,
            g.Name,
            g.DisplayName,
            g.Description,
            g.ProviderType,
            g.MerchantId,
            string.IsNullOrEmpty(g.ApiKey) ? null : "••••••••",
            null,
            null,
            string.IsNullOrEmpty(g.Password) ? null : "••••••••",
            g.BaseUrl,
            null,
            g.IsSandbox,
            g.IsActive,
            g.IsDefault,
            g.DisplayOrder,
            g.CreatedAtUtc);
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

    /// <summary>
    /// Releases all active stock reservations associated with an order.
    /// Called when payment fails, is cancelled, or expires.
    /// </summary>
    private async Task ReleaseOrderReservationsAsync(Guid orderId, CancellationToken cancellationToken)
    {
        var orderRefId = orderId.ToString();
        var reservations = await _context.StockReservations
            .Where(r => r.ReferenceType == "Order" && r.ReferenceId == orderRefId && r.Status == Shop.Domain.Modules.Inventory.StockReservationStatus.Active)
            .ToListAsync(cancellationToken);

        foreach (var res in reservations)
        {
            try
            {
                await _inventoryService.ReleaseReservationAsync(res.Id, cancellationToken);
            }
            catch (Exception)
            {
                // Log but continue releasing other reservations
                // In production, use proper logging
            }
        }
    }
}
