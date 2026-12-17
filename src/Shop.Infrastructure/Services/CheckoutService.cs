using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Shop.Application.Common;
using Shop.Application.Modules.Checkout;
using Shop.Application.Modules.Inventory;
using Shop.Application.Modules.Notifications;
using Shop.Application.Modules.Orders;
using Shop.Application.Modules.Pricing;
using Shop.Application.Modules.Promotions;
using Shop.Application.Modules.Shipping;
using Shop.Domain.Modules.Cart;
using Shop.Domain.Modules.Catalog;
using Shop.Domain.Modules.Orders;
using Shop.Domain.Modules.Shipping;
using Shop.Infrastructure.Persistence;

namespace Shop.Infrastructure.Services;

public class CheckoutService : ICheckoutService
{
    private readonly ShopDbContext _context;
    private readonly IPricingService _pricingService;
    private readonly IInventoryService _inventoryService;
    private readonly IPromotionService _promotionService;
    private readonly IShippingService _shippingService;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly ICurrentUserService _currentUserService;
    private readonly INotificationService _notificationService;
    private readonly ILogger<CheckoutService> _logger;

    public CheckoutService(
        ShopDbContext context,
        IPricingService pricingService,
        IInventoryService inventoryService,
        IPromotionService promotionService,
        IShippingService shippingService,
        IDateTimeProvider dateTimeProvider,
        ICurrentUserService currentUserService,
        INotificationService notificationService,
        ILogger<CheckoutService> logger)
    {
        _context = context;
        _pricingService = pricingService;
        _inventoryService = inventoryService;
        _promotionService = promotionService;
        _shippingService = shippingService;
        _dateTimeProvider = dateTimeProvider;
        _currentUserService = currentUserService;
        _notificationService = notificationService;
        _logger = logger;
    }

    public async Task<Result<CheckoutEstimateDto>> EstimateCheckoutAsync(Guid? customerId, CheckoutEstimateRequestDto request, CancellationToken cancellationToken = default)
    {
        var cart = await GetCartAsync(customerId, request.GuestId, cancellationToken);
        if (cart is null || cart.Items.Count == 0)
        {
            return Error.Validation("Checkout.EmptyCart", "Cannot estimate checkout on an empty cart.");
        }

        var itemEstimates = new List<CheckoutItemEstimateDto>();
        var blockingIssues = new List<string>();
        var staleItemIds = new List<Guid>();
        decimal subtotal = 0m;

        foreach (var item in cart.Items.ToList())
        {
            var variant = await _context.ProductVariants
                .AsNoTracking()
                .Include(v => v.Product)
                .FirstOrDefaultAsync(v => v.Id == item.ProductVariantId, cancellationToken);

            if (variant is null || variant.Product is null)
            {
                staleItemIds.Add(item.Id);
                continue;
            }

            // Recalculate price strictly from backend
            var priceResult = await _pricingService.CalculatePriceAsync(variant.Id, cancellationToken);
            var unitPrice = priceResult.IsSuccess ? priceResult.Value.PriceBeforeTax : variant.Price;
            var lineTotal = Math.Round(unitPrice * item.Quantity, 2, MidpointRounding.AwayFromZero);
            subtotal += lineTotal;

            // Check stock availability
            var stockSummary = await _inventoryService.GetStockSummaryAsync(variant.Id, cancellationToken);
            var availableStock = variant.IsActive && stockSummary.IsSuccess ? stockSummary.Value.TotalAvailable : 0;
            var isAvailable = variant.IsActive && availableStock >= item.Quantity;

            if (!variant.IsActive)
            {
                blockingIssues.Add($"کالای «{variant.Product.Name}» ({variant.Sku}) در حال حاضر غیرفعال است و قابل سفارش نیست. لطفاً آن را از سبد خرید حذف کنید.");
            }
            else if (!isAvailable)
            {
                blockingIssues.Add($"موجودی کالای «{variant.Product.Name}» ({variant.Sku}) کافی نیست. موجودی: {availableStock}، درخواستی: {item.Quantity}.");
            }

            itemEstimates.Add(new CheckoutItemEstimateDto(
                variant.Id,
                variant.Product.Name,
                variant.Sku,
                unitPrice,
                item.Quantity,
                lineTotal,
                isAvailable,
                availableStock));
        }

        if (staleItemIds.Count > 0)
        {
            foreach (var staleId in staleItemIds)
            {
                cart.RemoveItem(staleId);
            }
            await _context.SaveChangesAsync(cancellationToken);

            if (cart.Items.Count == 0)
            {
                return Error.Validation("Checkout.EmptyCart", "Cannot estimate checkout on an empty cart.");
            }
        }

        // Coupon discount
        decimal discountAmount = 0m;
        if (!string.IsNullOrWhiteSpace(cart.CouponCode))
        {
            var couponResult = await _promotionService.ValidateAndCalculateDiscountAsync(cart.CouponCode, subtotal, customerId, items: null, cancellationToken);
            if (couponResult.IsSuccess)
            {
                discountAmount = couponResult.Value;
            }
        }

        var discountedSubtotal = Math.Max(0m, subtotal - discountAmount);

        // Shipping calculation (zone and rule-based if address given)
        var shippingAddress = request.ResolveShippingAddress();
        decimal shippingFee = 0m;
        if (request.ShippingMethodId.HasValue)
        {
            var feeResult = await _shippingService.CalculateShippingFeeAsync(request.ShippingMethodId.Value, shippingAddress, discountedSubtotal, totalWeightKg: 0m, cancellationToken);
            if (feeResult.IsSuccess)
            {
                shippingFee = feeResult.Value;
            }
        }
        else
        {
            // First active shipping method as default estimate
            var defaultShipping = await _context.ShippingMethods.FirstOrDefaultAsync(s => s.IsActive, cancellationToken);
            if (defaultShipping is not null)
            {
                var feeResult = await _shippingService.CalculateShippingFeeAsync(defaultShipping.Id, shippingAddress, discountedSubtotal, totalWeightKg: 0m, cancellationToken);
                shippingFee = feeResult.IsSuccess ? feeResult.Value : defaultShipping.CalculateShippingFee(discountedSubtotal);
            }
        }

        // Tax calculation on taxable amount
        var defaultTaxRule = await _context.TaxRules.FirstOrDefaultAsync(t => t.IsActive && t.IsDefault, cancellationToken);
        decimal taxAmount = 0m;
        if (defaultTaxRule is not null)
        {
            taxAmount = defaultTaxRule.CalculateTax(discountedSubtotal);
        }

        var totalAmount = discountedSubtotal + shippingFee + taxAmount;

        // Get store currency from the first price calculation
        var storeCurrency = "IRR";
        if (cart.Items.Count > 0)
        {
            var firstVariantId = cart.Items.First().ProductVariantId;
            var priceResult = await _pricingService.CalculatePriceAsync(firstVariantId, cancellationToken);
            if (priceResult.IsSuccess)
            {
                storeCurrency = priceResult.Value.Currency;
            }
        }

        var estimate = new CheckoutEstimateDto(
            Subtotal: Math.Round(subtotal, 2, MidpointRounding.AwayFromZero),
            DiscountAmount: Math.Round(discountAmount, 2, MidpointRounding.AwayFromZero),
            CouponCode: cart.CouponCode,
            ShippingFee: Math.Round(shippingFee, 2, MidpointRounding.AwayFromZero),
            TaxAmount: Math.Round(taxAmount, 2, MidpointRounding.AwayFromZero),
            TotalAmount: Math.Round(totalAmount, 2, MidpointRounding.AwayFromZero),
            Currency: storeCurrency,
            Items: itemEstimates,
            CanProceedToOrder: blockingIssues.Count == 0,
            BlockingIssues: blockingIssues);

        return Result<CheckoutEstimateDto>.Success(estimate);
    }

    public async Task<Result<OrderConfirmationDto>> CreateOrderFromCartAsync(Guid? customerId, CreateOrderRequestDto request, CancellationToken cancellationToken = default)
    {
        // 1. Idempotency Check: Prevent duplicate order processing
        if (!string.IsNullOrWhiteSpace(request.IdempotencyKey))
        {
            var existingOrder = await _context.Orders
                .AsNoTracking()
                .FirstOrDefaultAsync(o => o.IdempotencyKey == request.IdempotencyKey.Trim(), cancellationToken);

            if (existingOrder is not null)
            {
                return Result<OrderConfirmationDto>.Success(new OrderConfirmationDto(
                    existingOrder.Id,
                    existingOrder.OrderNumber,
                    existingOrder.Status,
                    existingOrder.TotalAmount,
                    existingOrder.Currency,
                    existingOrder.CreatedAtUtc));
            }
        }

        // 2. Fetch Cart
        var cart = await GetCartAsync(customerId, request.GuestId, cancellationToken);
        if (cart is null || cart.Items.Count == 0)
        {
            return Error.Validation("Checkout.EmptyCart", "Cannot create order from an empty cart.");
        }

        // 3. Resolve Shipping Method
        var shippingMethod = await _context.ShippingMethods.FirstOrDefaultAsync(s => s.Id == request.ShippingMethodId && s.IsActive, cancellationToken);
        if (shippingMethod is null)
        {
            return Error.NotFound("Checkout.ShippingMethodNotFound", "Selected shipping method is invalid or inactive.");
        }

        // 4. Validate Inventory and Recalculate Backend Prices
        var orderItemsData = new List<(ProductVariant Variant, string ProductName, decimal BasePrice, decimal DiscountAmount, int Quantity)>();
        decimal subtotal = 0m;

        foreach (var item in cart.Items.ToList())
        {
            var variant = await _context.ProductVariants
                .Include(v => v.Product)
                .FirstOrDefaultAsync(v => v.Id == item.ProductVariantId, cancellationToken);

            if (variant is null || variant.Product is null)
            {
                // Remove orphaned items whose product/variant was deleted so subsequent cart loads and estimates stay clean
                var allStaleIds = new List<Guid>();
                foreach (var ci in cart.Items.ToList())
                {
                    var exists = await _context.ProductVariants
                        .AsNoTracking()
                        .AnyAsync(v => v.Id == ci.ProductVariantId && v.Product != null, cancellationToken);
                    if (!exists)
                    {
                        allStaleIds.Add(ci.Id);
                    }
                }
                foreach (var staleId in allStaleIds)
                {
                    cart.RemoveItem(staleId);
                }
                await _context.SaveChangesAsync(cancellationToken);

                return Error.Validation(
                    "Checkout.ProductUnavailable",
                    "برخی از کالاهای سبد خرید شما دیگر موجود نیستند یا حذف شده‌اند. سبد خرید به‌روزرسانی شد؛ لطفاً اقلام سفارش را بررسی و مجدداً تلاش کنید.");
            }

            if (!variant.IsActive)
            {
                return Error.Validation(
                    "Checkout.ProductUnavailable",
                    $"کالای «{variant.Product.Name}» ({variant.Sku}) در حال حاضر غیرفعال است و قابل سفارش نیست.");
            }

            // Check inventory
            var stockSummary = await _inventoryService.GetStockSummaryAsync(variant.Id, cancellationToken);
            if (!stockSummary.IsSuccess || stockSummary.Value.TotalAvailable < item.Quantity)
            {
                var available = stockSummary.IsSuccess ? stockSummary.Value.TotalAvailable : 0;
                return Error.Validation(
                    "Checkout.InsufficientStock",
                    $"موجودی کالای «{variant.Product.Name}» ({variant.Sku}) کافی نیست. موجودی: {available}، درخواستی: {item.Quantity}.");
            }

            // Recalculate price strictly from backend (NEVER trusting client input)
            var priceResult = await _pricingService.CalculatePriceAsync(variant.Id, cancellationToken);
            var basePrice = priceResult.IsSuccess ? priceResult.Value.BasePrice : variant.Price;
            var discountPerUnit = priceResult.IsSuccess ? priceResult.Value.DiscountAmount : 0m;
            var unitPrice = priceResult.IsSuccess ? priceResult.Value.PriceBeforeTax : basePrice;

            var lineTotal = Math.Round(unitPrice * item.Quantity, 2, MidpointRounding.AwayFromZero);
            subtotal += lineTotal;

            orderItemsData.Add((variant, variant.Product.Name, basePrice, discountPerUnit, item.Quantity));
        }

        // 5. Coupon Discount
        decimal couponDiscount = 0m;
        if (!string.IsNullOrWhiteSpace(cart.CouponCode))
        {
            var couponResult = await _promotionService.ValidateAndCalculateDiscountAsync(cart.CouponCode, subtotal, customerId, items: null, cancellationToken);
            if (couponResult.IsSuccess)
            {
                couponDiscount = couponResult.Value;
            }
        }

        var discountedSubtotal = Math.Max(0m, subtotal - couponDiscount);

        // 6. Shipping Fee & Tax (Zone and rule-based if available)
        var shippingFeeResult = await _shippingService.CalculateShippingFeeAsync(shippingMethod.Id, request.ShippingAddress, discountedSubtotal, totalWeightKg: 0m, cancellationToken);
        var shippingFee = shippingFeeResult.IsSuccess ? shippingFeeResult.Value : shippingMethod.CalculateShippingFee(discountedSubtotal);

        var defaultTaxRule = await _context.TaxRules.FirstOrDefaultAsync(t => t.IsActive && t.IsDefault, cancellationToken);
        decimal taxAmount = defaultTaxRule != null ? defaultTaxRule.CalculateTax(discountedSubtotal) : 0m;

        var grandTotal = discountedSubtotal + shippingFee + taxAmount;

        // 7. Create Order Aggregate
        var now = _dateTimeProvider.UtcNow;
        var orderNumber = $"ORD-{now:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";

        var customerEmail = request.CustomerEmail;
        if (string.IsNullOrWhiteSpace(customerEmail) && customerId.HasValue)
        {
            var user = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == customerId.Value, cancellationToken);
            if (user != null)
            {
                customerEmail = user.Email;
            }
        }

        if (string.IsNullOrWhiteSpace(customerEmail))
        {
            return Error.Validation("Checkout.MissingEmail", "Customer email is required to create an order.");
        }

        if (request.ShippingAddress is null)
        {
            return Error.Validation("Checkout.MissingShippingAddress", "Shipping address is required to create an order.");
        }

        var customerPhone = request.CustomerPhone ?? request.ShippingAddress.PhoneNumber;

        var shippingAddress = new Domain.Modules.Shipping.Address(
            request.ShippingAddress.FullName,
            request.ShippingAddress.StreetLine1,
            request.ShippingAddress.City,
            request.ShippingAddress.PostalCode,
            request.ShippingAddress.Country,
            request.ShippingAddress.PhoneNumber,
            request.ShippingAddress.StreetLine2,
            request.ShippingAddress.StateOrProvince);

        Domain.Modules.Shipping.Address? billingAddress = null;
        if (request.BillingAddress is not null)
        {
            billingAddress = new Domain.Modules.Shipping.Address(
                request.BillingAddress.FullName,
                request.BillingAddress.StreetLine1,
                request.BillingAddress.City,
                request.BillingAddress.PostalCode,
                request.BillingAddress.Country,
                request.BillingAddress.PhoneNumber,
                request.BillingAddress.StreetLine2,
                request.BillingAddress.StateOrProvince);
        }

        // Get store currency from the first price calculation
        var storeCurrency = "IRR";
        if (orderItemsData.Count > 0)
        {
            var firstVariantId = orderItemsData[0].Variant.Id;
            var priceResult = await _pricingService.CalculatePriceAsync(firstVariantId, cancellationToken);
            if (priceResult.IsSuccess)
            {
                storeCurrency = priceResult.Value.Currency;
            }
        }

        var order = Order.Create(
            orderNumber: orderNumber,
            customerEmail: customerEmail,
            shippingAddress: shippingAddress,
            shippingMethodName: shippingMethod.Name,
            shippingFee: shippingFee,
            subtotal: subtotal,
            discountAmount: couponDiscount,
            taxAmount: taxAmount,
            totalAmount: grandTotal,
            currency: storeCurrency,
            customerId: customerId,
            customerPhone: customerPhone,
            billingAddress: billingAddress,
            shippingMethodId: shippingMethod.Id,
            couponCode: cart.CouponCode,
            idempotencyKey: request.IdempotencyKey,
            notes: request.Notes,
            createdBy: _currentUserService.UserId?.ToString());

        foreach (var item in orderItemsData)
        {
            order.AddItem(
                productVariantId: item.Variant.Id,
                productId: item.Variant.ProductId,
                productName: item.ProductName,
                variantSku: item.Variant.Sku,
                unitPrice: item.BasePrice,
                discountAmount: item.DiscountAmount,
                quantity: item.Quantity);
        }

        _context.Orders.Add(order);

        // 8. Synchronize with Inventory: Concurrency-Safe Stock Reservation for each item with atomic rollback compensation
        var orderRefId = order.Id.ToString();
        var reservedIds = new List<Guid>();

        foreach (var item in orderItemsData)
        {
            var resResult = await _inventoryService.ReserveStockAsync(new StockReservationRequestDto(
                ProductVariantId: item.Variant.Id,
                Quantity: item.Quantity,
                ReferenceType: "Order",
                ReferenceId: orderRefId,
                ExpiryMinutes: 30), cancellationToken);

            if (resResult.IsFailure)
            {
                // Concurrency reservation failed (e.g. parallel checkout grabbed last item)
                // Roll back any items successfully reserved in this transaction
                foreach (var resId in reservedIds)
                {
                    await _inventoryService.ReleaseReservationAsync(resId, cancellationToken);
                }

                return Error.Validation("Checkout.StockReservationFailed", $"Failed to reserve stock for '{item.Variant.Sku}': {resResult.Error.Description}");
            }

            reservedIds.Add(resResult.Value.Id);
        }

        // 9. Record coupon usage if applied
        if (!string.IsNullOrWhiteSpace(cart.CouponCode))
        {
            await _promotionService.RecordCouponUsageAsync(cart.CouponCode, order.CustomerId, order.Id, order.DiscountAmount, cancellationToken);
        }

        // 10. Clear cart upon successful order creation
        cart.Clear();

        await _context.SaveChangesAsync(cancellationToken);

        // 11. Dispatch OrderCreated Notification Event in background
        try
        {
            var phone = customerPhone ?? order.ShippingAddress.PhoneNumber;
            if (!string.IsNullOrWhiteSpace(phone))
            {
                var tokens = new Dictionary<string, string>
                {
                    ["OrderNumber"] = order.OrderNumber,
                    ["CustomerName"] = order.ShippingAddress.FullName,
                    ["TotalAmount"] = order.TotalAmount.ToString("N0")
                };

                await _notificationService.EnqueueNotificationAsync(
                    notificationType: "OrderCreated",
                    recipient: phone,
                    channel: Domain.Modules.Notifications.NotificationChannel.Sms,
                    tokens: tokens,
                    language: "fa",
                    orderId: order.Id,
                    idempotencyKey: $"OrderCreated_{order.Id}",
                    cancellationToken: cancellationToken);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to enqueue OrderCreated notification for order {OrderNumber}.", order.OrderNumber);
        }

        return Result<OrderConfirmationDto>.Success(new OrderConfirmationDto(
            order.Id,
            order.OrderNumber,
            order.Status,
            order.TotalAmount,
            order.Currency,
            order.CreatedAtUtc));
    }

    private async Task<Cart?> GetCartAsync(Guid? customerId, Guid? guestId, CancellationToken cancellationToken)
    {
        if (customerId.HasValue)
        {
            return await _context.Carts
                .Include(c => c.Items)
                .FirstOrDefaultAsync(c => c.CustomerId == customerId.Value, cancellationToken);
        }
        else if (guestId.HasValue)
        {
            return await _context.Carts
                .Include(c => c.Items)
                .FirstOrDefaultAsync(c => c.GuestId == guestId.Value, cancellationToken);
        }

        return null;
    }
}
