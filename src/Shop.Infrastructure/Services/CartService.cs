using Microsoft.EntityFrameworkCore;
using Shop.Application.Common;
using Shop.Application.Modules.Cart;
using Shop.Application.Modules.Inventory;
using Shop.Application.Modules.Pricing;
using Shop.Application.Modules.Promotions;
using Shop.Domain.Modules.Cart;
using Shop.Infrastructure.Persistence;

namespace Shop.Infrastructure.Services;

public class CartService : ICartService
{
    private readonly ShopDbContext _context;
    private readonly IPricingService _pricingService;
    private readonly IInventoryService _inventoryService;
    private readonly IPromotionService _promotionService;

    public CartService(
        ShopDbContext context,
        IPricingService pricingService,
        IInventoryService inventoryService,
        IPromotionService promotionService)
    {
        _context = context;
        _pricingService = pricingService;
        _inventoryService = inventoryService;
        _promotionService = promotionService;
    }

    public async Task<Result<CartDto>> GetCartAsync(Guid? customerId, Guid? guestId, CancellationToken cancellationToken = default)
    {
        if (customerId.HasValue && guestId.HasValue && guestId.Value != Guid.Empty)
        {
            var guestCart = await _context.Carts
                .Include(c => c.Items)
                .FirstOrDefaultAsync(c => c.GuestId == guestId.Value, cancellationToken);

            if (guestCart is not null && guestCart.Items.Count > 0)
            {
                return await MergeGuestCartAsync(customerId.Value, guestId.Value, cancellationToken);
            }
        }

        var cart = await GetOrCreateCartEntityAsync(customerId, guestId, cancellationToken);
        return await MapToCartDtoAsync(cart, cancellationToken);
    }

    public async Task<Result<CartDto>> AddItemAsync(Guid? customerId, AddItemToCartRequestDto request, CancellationToken cancellationToken = default)
    {
        var variant = await _context.ProductVariants
            .AsNoTracking()
            .Include(v => v.Product)
            .FirstOrDefaultAsync(v => v.Id == request.ProductVariantId, cancellationToken);

        if (variant is null || variant.Product is null)
        {
            return Error.NotFound("Cart.VariantNotFound", $"Product variant with id '{request.ProductVariantId}' was not found.");
        }

        if (!variant.IsActive)
        {
            return Error.Validation("Cart.VariantInactive", $"کالای «{variant.Product.Name}» در حال حاضر غیرفعال است.");
        }

        var cart = await GetOrCreateCartEntityAsync(customerId, request.GuestId, cancellationToken);
        cart.AddItem(request.ProductVariantId, request.Quantity);

        await _context.SaveChangesAsync(cancellationToken);
        return await MapToCartDtoAsync(cart, cancellationToken);
    }

    public async Task<Result<CartDto>> UpdateItemQuantityAsync(Guid? customerId, Guid productVariantId, UpdateCartItemQuantityRequestDto request, CancellationToken cancellationToken = default)
    {
        var cartEntity = await GetOrCreateCartEntityAsync(customerId, request.GuestId, cancellationToken);
        var existingItem = cartEntity.Items.FirstOrDefault(i => i.Id == productVariantId || i.ProductVariantId == productVariantId);
        var targetVariantId = existingItem != null ? existingItem.ProductVariantId : productVariantId;

        // Check stock availability for the requested quantity (skip for removal)
        if (request.Quantity > 0)
        {
            var variant = await _context.ProductVariants
                .AsNoTracking()
                .Include(v => v.Product)
                .FirstOrDefaultAsync(v => v.Id == targetVariantId, cancellationToken);

            if (variant is null || variant.Product is null)
            {
                if (existingItem is not null)
                {
                    cartEntity.RemoveItem(existingItem.Id);
                    await _context.SaveChangesAsync(cancellationToken);
                }
                return Error.NotFound("Cart.VariantNotFound", $"Product variant with id '{targetVariantId}' was not found.");
            }

            if (!variant.IsActive)
            {
                return Error.Validation("Cart.VariantInactive", $"کالای «{variant.Product.Name}» در حال حاضر غیرفعال است.");
            }

            var stockSummary = await _inventoryService.GetStockSummaryAsync(variant.Id, cancellationToken);
            if (stockSummary.IsFailure)
            {
                return Error.Validation("Cart.StockCheckFailed", $"Could not verify stock for variant '{variant.Sku}'.");
            }

            var availableStock = stockSummary.Value.TotalAvailable;
            if (availableStock < request.Quantity)
            {
                return Error.Validation("Cart.InsufficientStock", 
                    $"موجودی محصول «{variant.Product.Name}» برای تعداد درخواستی کافی نیست. موجودی موجود: {availableStock}, درخواستی: {request.Quantity}.");
            }
        }

        cartEntity.UpdateItemQuantity(targetVariantId, request.Quantity);

        await _context.SaveChangesAsync(cancellationToken);
        return await MapToCartDtoAsync(cartEntity, cancellationToken);
    }

    public async Task<Result<CartDto>> RemoveItemAsync(Guid? customerId, Guid productVariantId, Guid? guestId = null, CancellationToken cancellationToken = default)
    {
        var cart = await GetOrCreateCartEntityAsync(customerId, guestId, cancellationToken);
        var existingItem = cart.Items.FirstOrDefault(i => i.Id == productVariantId || i.ProductVariantId == productVariantId);
        var targetVariantId = existingItem != null ? existingItem.ProductVariantId : productVariantId;
        cart.RemoveItem(targetVariantId);

        await _context.SaveChangesAsync(cancellationToken);
        return await MapToCartDtoAsync(cart, cancellationToken);
    }

    public async Task<Result<CartDto>> ApplyCouponAsync(Guid? customerId, ApplyCouponRequestDto request, CancellationToken cancellationToken = default)
    {
        var cart = await GetOrCreateCartEntityAsync(customerId, request.GuestId, cancellationToken);

        // Pre-validate coupon exists and is active
        var couponResult = await _promotionService.GetCouponByCodeAsync(request.CouponCode, cancellationToken);
        if (couponResult.IsFailure)
        {
            return couponResult.Error;
        }

        cart.ApplyCoupon(request.CouponCode);
        await _context.SaveChangesAsync(cancellationToken);

        return await MapToCartDtoAsync(cart, cancellationToken);
    }

    public async Task<Result<CartDto>> RemoveCouponAsync(Guid? customerId, Guid? guestId = null, CancellationToken cancellationToken = default)
    {
        var cart = await GetOrCreateCartEntityAsync(customerId, guestId, cancellationToken);
        cart.RemoveCoupon();

        await _context.SaveChangesAsync(cancellationToken);
        return await MapToCartDtoAsync(cart, cancellationToken);
    }

    public async Task<Result<CartDto>> MergeGuestCartAsync(Guid customerId, Guid guestId, CancellationToken cancellationToken = default)
    {
        var guestCart = await _context.Carts
            .Include(c => c.Items)
            .FirstOrDefaultAsync(c => c.GuestId == guestId, cancellationToken);

        var customerCart = await _context.Carts
            .Include(c => c.Items)
            .FirstOrDefaultAsync(c => c.CustomerId == customerId, cancellationToken);

        if (customerCart is null)
        {
            if (guestCart is not null)
            {
                guestCart.AssociateWithCustomer(customerId);
                await _context.SaveChangesAsync(cancellationToken);
                return await MapToCartDtoAsync(guestCart, cancellationToken);
            }
            customerCart = Cart.Create(customerId: customerId);
            _context.Carts.Add(customerCart);
            await _context.SaveChangesAsync(cancellationToken);
            return await MapToCartDtoAsync(customerCart, cancellationToken);
        }

        if (guestCart is not null)
        {
            customerCart.MergeWith(guestCart);
            _context.Carts.Remove(guestCart);
            await _context.SaveChangesAsync(cancellationToken);
        }

        return await MapToCartDtoAsync(customerCart, cancellationToken);
    }

    public async Task<Result> ClearCartAsync(Guid? customerId, Guid? guestId, CancellationToken cancellationToken = default)
    {
        var cart = await GetOrCreateCartEntityAsync(customerId, guestId, cancellationToken);
        cart.Clear();
        await _context.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    #region Helper Methods
    private async Task<Cart> GetOrCreateCartEntityAsync(Guid? customerId, Guid? guestId, CancellationToken cancellationToken)
    {
        Cart? cart = null;

        if (customerId.HasValue)
        {
            cart = await _context.Carts
                .Include(c => c.Items)
                .FirstOrDefaultAsync(c => c.CustomerId == customerId.Value, cancellationToken);
        }
        else if (guestId.HasValue)
        {
            cart = await _context.Carts
                .Include(c => c.Items)
                .FirstOrDefaultAsync(c => c.GuestId == guestId.Value, cancellationToken);
        }

        if (cart is null)
        {
            Guid? effectiveGuestId = customerId.HasValue ? null : (guestId ?? Guid.NewGuid());
            cart = Cart.Create(customerId, effectiveGuestId);
            _context.Carts.Add(cart);
            await _context.SaveChangesAsync(cancellationToken);
        }

        return cart;
    }

    private async Task<Result<CartDto>> MapToCartDtoAsync(Cart cart, CancellationToken cancellationToken)
    {
        var itemDetails = new List<CartItemDetailDto>();
        var staleItemIds = new List<Guid>();
        decimal subtotal = 0m;

        foreach (var item in cart.Items.ToList())
        {
            var variant = await _context.ProductVariants
                .AsNoTracking()
                .Include(v => v.Product).ThenInclude(p => p.Images)
                .FirstOrDefaultAsync(v => v.Id == item.ProductVariantId, cancellationToken);

            if (variant is null || variant.Product is null)
            {
                staleItemIds.Add(item.Id);
                continue;
            }

            // Compute backend price
            var priceResult = await _pricingService.CalculatePriceAsync(variant.Id, cancellationToken);
            var basePrice = priceResult.IsSuccess ? priceResult.Value.BasePrice : variant.Price;
            var salePrice = priceResult.IsSuccess ? priceResult.Value.SalePrice : null;
            var discountPerUnit = priceResult.IsSuccess ? priceResult.Value.DiscountAmount : 0m;
            var finalUnitPrice = priceResult.IsSuccess ? priceResult.Value.PriceBeforeTax : basePrice;

            var lineTotal = Math.Round(finalUnitPrice * item.Quantity, 2, MidpointRounding.AwayFromZero);
            subtotal += lineTotal;

            // Check stock
            var stockSummary = await _inventoryService.GetStockSummaryAsync(variant.Id, cancellationToken);
            var availableStock = variant.IsActive && stockSummary.IsSuccess ? stockSummary.Value.TotalAvailable : 0;
            var isInStock = variant.IsActive && availableStock >= item.Quantity;

            var mainImage = variant.Product.Images.OrderBy(i => !i.IsMain).ThenBy(i => i.DisplayOrder).Select(i => i.Url).FirstOrDefault();

            itemDetails.Add(new CartItemDetailDto(
                Id: item.Id,
                ProductVariantId: variant.Id,
                ProductName: variant.Product.Name,
                Sku: variant.Sku,
                MainImageUrl: mainImage,
                BasePrice: basePrice,
                SalePrice: salePrice,
                DiscountPerUnit: discountPerUnit,
                FinalUnitPrice: finalUnitPrice,
                Quantity: item.Quantity,
                LineTotal: lineTotal,
                IsInStock: isInStock,
                AvailableStock: availableStock,
                ProductId: variant.Product.Id,
                ProductSlug: variant.Product.Slug));
        }

        var cartModified = false;
        if (staleItemIds.Count > 0)
        {
            // Prune orphaned cart items whose product or variant was deleted so they cannot silently poison checkout
            foreach (var staleId in staleItemIds)
            {
                cart.RemoveItem(staleId);
            }
            cartModified = true;
        }

        decimal discountAmount = 0m;
        if (!string.IsNullOrWhiteSpace(cart.CouponCode))
        {
            var couponResult = await _promotionService.ValidateAndCalculateDiscountAsync(cart.CouponCode, subtotal, cart.CustomerId, items: null, cancellationToken);
            if (couponResult.IsSuccess)
            {
                discountAmount = couponResult.Value;
            }
            else
            {
                cart.RemoveCoupon();
                cartModified = true;
            }
        }

        if (cartModified)
        {
            await _context.SaveChangesAsync(cancellationToken);
        }

        var total = Math.Max(0m, subtotal - discountAmount);

        var dto = new CartDto(
            Id: cart.Id,
            CustomerId: cart.CustomerId,
            GuestId: cart.GuestId,
            CouponCode: cart.CouponCode,
            Subtotal: Math.Round(subtotal, 2, MidpointRounding.AwayFromZero),
            DiscountAmount: Math.Round(discountAmount, 2, MidpointRounding.AwayFromZero),
            Total: Math.Round(total, 2, MidpointRounding.AwayFromZero),
            Items: itemDetails);

        return Result<CartDto>.Success(dto);
    }
    #endregion
}
