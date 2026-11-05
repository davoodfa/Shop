using FluentAssertions;
using Shop.Domain.Modules.Catalog;
using Xunit;

namespace Shop.UnitTests.Catalog;

public class CatalogDomainTests
{
    [Fact]
    public void Product_Create_WithValidData_ShouldSucceed()
    {
        var product = Product.Create("iPhone 16 Pro", "iphone-16-pro", 999.99m, "Apple's latest flagship", "Full description here");

        product.Should().NotBeNull();
        product.Name.Should().Be("iPhone 16 Pro");
        product.Slug.Should().Be("iphone-16-pro");
        product.BasePrice.Should().Be(999.99m);
        product.Status.Should().Be(ProductStatus.Draft);
        product.Variants.Should().BeEmpty();
        product.Images.Should().BeEmpty();
    }

    [Fact]
    public void Product_Create_WithInvalidData_ShouldThrow()
    {
        var act1 = () => Product.Create("", "valid-slug", 100m);
        act1.Should().Throw<ArgumentException>().WithMessage("*Product name is required*");

        var act2 = () => Product.Create("Valid Name", "", 100m);
        act2.Should().Throw<ArgumentException>().WithMessage("*Product slug is required*");

        var act3 = () => Product.Create("Valid Name", "valid-slug", -10m);
        act3.Should().Throw<ArgumentException>().WithMessage("*Base price cannot be negative*");
    }

    [Fact]
    public void Product_PublishAndUnpublish_ShouldUpdateStatus()
    {
        var product = Product.Create("iPhone 16 Pro", "iphone-16-pro", 999.99m);
        product.Status.Should().Be(ProductStatus.Draft);

        product.Publish();
        product.Status.Should().Be(ProductStatus.Published);

        product.Unpublish();
        product.Status.Should().Be(ProductStatus.Draft);

        product.Archive();
        product.Status.Should().Be(ProductStatus.Archived);
    }

    [Fact]
    public void Product_AddVariant_ShouldAddVariantAndEnforceUniqueSku()
    {
        var product = Product.Create("iPhone 16 Pro", "iphone-16-pro", 999.99m);

        var variant1 = product.AddVariant("IPHONE16-PRO-128-BLK", 999.99m, weightKg: 0.2);
        variant1.Should().NotBeNull();
        variant1.Sku.Should().Be("IPHONE16-PRO-128-BLK");
        product.Variants.Should().HaveCount(1);

        // Duplicate SKU on same product should throw InvalidOperationException
        var actDuplicate = () => product.AddVariant("IPHONE16-PRO-128-BLK", 1099.99m);
        actDuplicate.Should().Throw<InvalidOperationException>().WithMessage("*already exists*");
    }

    [Fact]
    public void Product_ImageManagement_ShouldMaintainMainImageInvariant()
    {
        var product = Product.Create("iPhone 16 Pro", "iphone-16-pro", 999.99m);

        // First image added automatically becomes main image
        var img1 = product.AddImage("/uploads/img1.jpg", "Image 1");
        img1.IsMain.Should().BeTrue();
        product.Images.Should().HaveCount(1);

        // Second image added not main by default
        var img2 = product.AddImage("/uploads/img2.jpg", "Image 2", isMain: false);
        img2.IsMain.Should().BeFalse();
        product.Images.First(i => i.Id == img1.Id).IsMain.Should().BeTrue();

        // Explicitly set img2 as main
        product.SetMainImage(img2.Id);
        product.Images.First(i => i.Id == img2.Id).IsMain.Should().BeTrue();
        product.Images.First(i => i.Id == img1.Id).IsMain.Should().BeFalse();

        // Removing main image should promote next image to main
        product.RemoveImage(img2.Id);
        product.Images.Should().HaveCount(1);
        product.Images.First(i => i.Id == img1.Id).IsMain.Should().BeTrue();
    }

    [Fact]
    public void Product_Specifications_ShouldSyncCorrectly()
    {
        var product = Product.Create("iPhone 16 Pro", "iphone-16-pro", 999.99m);

        var specs = new List<(string Group, string Name, string Value, int DisplayOrder)>
        {
            ("Display", "Size", "6.3 inch", 0),
            ("Display", "Refresh Rate", "120Hz", 1),
            ("Hardware", "Processor", "A18 Pro", 2)
        };

        product.SyncSpecifications(specs);
        product.Specifications.Should().HaveCount(3);
        product.Specifications.Should().Contain(s => s.Name == "Size" && s.Value == "6.3 inch");
    }

    [Fact]
    public void Category_SelfParent_ShouldThrowException()
    {
        var category = Category.Create("Smartphones", "smartphones");
        var act = () => category.Update("Smartphones", "smartphones", null, null, category.Id, 0);

        act.Should().Throw<InvalidOperationException>().WithMessage("*cannot be its own parent*");
    }

    [Fact]
    public void Attribute_AddAndRemoveValues_ShouldWorkAsExpected()
    {
        var attribute = ProductAttribute.Create("Color", "Product Color");
        var val1 = attribute.AddValue("Space Black", 0);
        var val2 = attribute.AddValue("Natural Titanium", 1);

        attribute.Values.Should().HaveCount(2);

        // Duplicate value addition returns existing
        var valDuplicate = attribute.AddValue("space black", 0);
        valDuplicate.Id.Should().Be(val1.Id);
        attribute.Values.Should().HaveCount(2);

        attribute.RemoveValue(val1.Id);
        attribute.Values.Should().HaveCount(1);
        attribute.Values.Should().NotContain(v => v.Id == val1.Id);
    }
}
