using FluentAssertions;
using Shop.Domain.Modules.Cart;
using Xunit;

namespace Shop.UnitTests.Cart;

public class CartDomainTests
{
    [Fact]
    public void Cart_AddItem_ShouldAddNewItem_WhenVariantNotInCart()
    {
        var cart = Domain.Modules.Cart.Cart.Create(customerId: Guid.NewGuid());
        var variantId = Guid.NewGuid();

        cart.AddItem(variantId, 2);

        cart.Items.Should().HaveCount(1);
        cart.Items.First().ProductVariantId.Should().Be(variantId);
        cart.Items.First().Quantity.Should().Be(2);
    }

    [Fact]
    public void Cart_AddItem_ShouldIncrementQuantity_WhenVariantAlreadyInCart()
    {
        var cart = Domain.Modules.Cart.Cart.Create(customerId: Guid.NewGuid());
        var variantId = Guid.NewGuid();

        cart.AddItem(variantId, 2);
        cart.AddItem(variantId, 3);

        cart.Items.Should().HaveCount(1);
        cart.Items.First().Quantity.Should().Be(5);
    }

    [Fact]
    public void Cart_UpdateQuantity_ToZero_ShouldRemoveItem()
    {
        var cart = Domain.Modules.Cart.Cart.Create(customerId: Guid.NewGuid());
        var variantId = Guid.NewGuid();

        cart.AddItem(variantId, 3);
        cart.UpdateItemQuantity(variantId, 0);

        cart.Items.Should().BeEmpty();
    }

    [Fact]
    public void Cart_RemoveItem_ShouldRemoveSpecifiedVariant()
    {
        var cart = Domain.Modules.Cart.Cart.Create(customerId: Guid.NewGuid());
        var variant1 = Guid.NewGuid();
        var variant2 = Guid.NewGuid();

        cart.AddItem(variant1, 2);
        cart.AddItem(variant2, 1);

        cart.RemoveItem(variant1);

        cart.Items.Should().HaveCount(1);
        cart.Items.First().ProductVariantId.Should().Be(variant2);
    }

    [Fact]
    public void Cart_Coupon_ApplyAndRemove_ShouldUpdateCouponCode()
    {
        var cart = Domain.Modules.Cart.Cart.Create(customerId: Guid.NewGuid());

        cart.ApplyCoupon("DISCOUNT10");
        cart.CouponCode.Should().Be("DISCOUNT10");

        cart.RemoveCoupon();
        cart.CouponCode.Should().BeNull();
    }

    [Fact]
    public void Cart_MergeWith_ShouldCombineItemsFromSourceCart()
    {
        var guestCart = Domain.Modules.Cart.Cart.Create(guestId: Guid.NewGuid());
        var customerCart = Domain.Modules.Cart.Cart.Create(customerId: Guid.NewGuid());

        var variantA = Guid.NewGuid();
        var variantB = Guid.NewGuid();

        guestCart.AddItem(variantA, 2);
        guestCart.AddItem(variantB, 1);

        customerCart.AddItem(variantA, 3);

        customerCart.MergeWith(guestCart);

        customerCart.Items.Should().HaveCount(2);
        customerCart.Items.First(i => i.ProductVariantId == variantA).Quantity.Should().Be(5);
        customerCart.Items.First(i => i.ProductVariantId == variantB).Quantity.Should().Be(1);
    }

    [Fact]
    public void Cart_Clear_ShouldRemoveAllItemsAndCoupon()
    {
        var cart = Domain.Modules.Cart.Cart.Create(customerId: Guid.NewGuid());
        cart.AddItem(Guid.NewGuid(), 2);
        cart.ApplyCoupon("TEST");

        cart.Clear();

        cart.Items.Should().BeEmpty();
        cart.CouponCode.Should().BeNull();
    }
}
