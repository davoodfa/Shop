using FluentAssertions;
using Shop.Application.Common;
using Shop.Domain.Common;
using Xunit;

namespace Shop.UnitTests.BuildingBlocks;

public class TestEntity : Entity<Guid>
{
    public string Name { get; set; } = string.Empty;

    public TestEntity(Guid id, string name) : base(id)
    {
        Name = name;
    }
}

public class Money : ValueObject
{
    public decimal Amount { get; }
    public string Currency { get; }

    public Money(decimal amount, string currency)
    {
        Amount = amount;
        Currency = currency;
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Amount;
        yield return Currency.ToUpperInvariant();
    }
}

public class BuildingBlockTests
{
    [Fact]
    public void Entities_WithSameId_ShouldBeEqual()
    {
        var id = Guid.NewGuid();
        var entity1 = new TestEntity(id, "Item A");
        var entity2 = new TestEntity(id, "Item B");

        entity1.Should().Be(entity2);
        (entity1 == entity2).Should().BeTrue();
    }

    [Fact]
    public void Entities_WithDifferentId_ShouldNotBeEqual()
    {
        var entity1 = new TestEntity(Guid.NewGuid(), "Item A");
        var entity2 = new TestEntity(Guid.NewGuid(), "Item A");

        entity1.Should().NotBe(entity2);
        (entity1 != entity2).Should().BeTrue();
    }

    [Fact]
    public void ValueObjects_WithSameValues_ShouldBeEqual()
    {
        var money1 = new Money(100.50m, "USD");
        var money2 = new Money(100.50m, "usd");

        money1.Should().Be(money2);
        (money1 == money2).Should().BeTrue();
    }

    [Fact]
    public void ValueObjects_WithDifferentValues_ShouldNotBeEqual()
    {
        var money1 = new Money(100.50m, "USD");
        var money2 = new Money(200.00m, "USD");

        money1.Should().NotBe(money2);
        (money1 != money2).Should().BeTrue();
    }

    [Fact]
    public void Result_Success_ShouldHoldValue()
    {
        var result = Result.Success("Test Value");

        result.IsSuccess.Should().BeTrue();
        result.IsFailure.Should().BeFalse();
        result.Value.Should().Be("Test Value");
        result.Error.Should().Be(Error.None);
    }

    [Fact]
    public void Result_Failure_ShouldContainError_AndThrowOnValueAccess()
    {
        var error = Error.NotFound("Product.NotFound", "Product was not found.");
        var result = Result.Failure<string>(error);

        result.IsSuccess.Should().BeFalse();
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(error);
        Action act = () => _ = result.Value;
        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void PagedList_ShouldCalculateTotalPagesCorrectly()
    {
        var items = new List<int> { 1, 2, 3, 4, 5 };
        var pagedList = new PagedList<int>(items, totalCount: 25, pageNumber: 2, pageSize: 5);

        pagedList.TotalPages.Should().Be(5);
        pagedList.HasPreviousPage.Should().BeTrue();
        pagedList.HasNextPage.Should().BeTrue();
        pagedList.Items.Should().HaveCount(5);
    }
}
