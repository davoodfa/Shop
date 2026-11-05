using FluentAssertions;
using Shop.Domain.Modules.Inventory;
using Xunit;

namespace Shop.UnitTests.Inventory;

public class InventoryDomainTests
{
    [Fact]
    public void StockItem_Create_ShouldComputeAvailableCorrectly()
    {
        var variantId = Guid.NewGuid();
        var warehouseId = Guid.NewGuid();
        var stockItem = StockItem.Create(variantId, warehouseId, "SKU-PRO-001", initialQuantityOnHand: 50, reorderPoint: 10);

        stockItem.QuantityOnHand.Should().Be(50);
        stockItem.QuantityReserved.Should().Be(0);
        stockItem.QuantityAvailable.Should().Be(50);
        stockItem.ReorderPoint.Should().Be(10);
    }

    [Fact]
    public void StockItem_Reserve_ShouldDecreaseAvailableStock()
    {
        var stockItem = StockItem.Create(Guid.NewGuid(), Guid.NewGuid(), "SKU-001", initialQuantityOnHand: 20);

        stockItem.Reserve(5);
        stockItem.QuantityOnHand.Should().Be(20);
        stockItem.QuantityReserved.Should().Be(5);
        stockItem.QuantityAvailable.Should().Be(15);
    }

    [Fact]
    public void StockItem_ReserveBeyondAvailable_ShouldThrowAndPreventOverselling()
    {
        var stockItem = StockItem.Create(Guid.NewGuid(), Guid.NewGuid(), "SKU-001", initialQuantityOnHand: 5);

        var act = () => stockItem.Reserve(6);
        act.Should().Throw<InvalidOperationException>().WithMessage("*Insufficient available stock*");
        stockItem.QuantityReserved.Should().Be(0);
        stockItem.QuantityAvailable.Should().Be(5);
    }

    [Fact]
    public void StockItem_ReleaseReservation_ShouldRestoreAvailableStock()
    {
        var stockItem = StockItem.Create(Guid.NewGuid(), Guid.NewGuid(), "SKU-001", initialQuantityOnHand: 10);
        stockItem.Reserve(4);
        stockItem.QuantityAvailable.Should().Be(6);

        stockItem.ReleaseReservation(4);
        stockItem.QuantityReserved.Should().Be(0);
        stockItem.QuantityAvailable.Should().Be(10);
    }

    [Fact]
    public void StockItem_CommitReservation_ShouldDeductPhysicalAndClearReserved()
    {
        var stockItem = StockItem.Create(Guid.NewGuid(), Guid.NewGuid(), "SKU-001", initialQuantityOnHand: 10);
        stockItem.Reserve(3);
        stockItem.QuantityAvailable.Should().Be(7);

        stockItem.CommitReservation(3);
        stockItem.QuantityOnHand.Should().Be(7);
        stockItem.QuantityReserved.Should().Be(0);
        stockItem.QuantityAvailable.Should().Be(7);
    }

    [Fact]
    public void StockItem_AdjustStock_ShouldEnforceInvariants()
    {
        var stockItem = StockItem.Create(Guid.NewGuid(), Guid.NewGuid(), "SKU-001", initialQuantityOnHand: 10);
        stockItem.Reserve(4);

        // Adjusting to 15 is valid
        stockItem.AdjustQuantity(15);
        stockItem.QuantityOnHand.Should().Be(15);
        stockItem.QuantityAvailable.Should().Be(11);

        // Adjusting below active reservation (4) is invalid when negative stock is disallowed
        var act = () => stockItem.AdjustQuantity(3);
        act.Should().Throw<InvalidOperationException>().WithMessage("*cannot be less than actively reserved stock*");
    }

    [Fact]
    public void StockMovement_Lifecycle_ShouldEnforceStateTransitions()
    {
        var sourceWh = Guid.NewGuid();
        var destWh = Guid.NewGuid();
        var movement = StockMovement.Create(Guid.NewGuid(), sourceWh, destWh, 10, "TR-001");

        movement.Status.Should().Be(StockMovementStatus.Pending);

        movement.Complete();
        movement.Status.Should().Be(StockMovementStatus.Completed);

        // Completing already completed should throw
        var act = () => movement.Complete();
        act.Should().Throw<InvalidOperationException>().WithMessage("*Cannot complete movement*");
    }
}
