using FluentAssertions;
using Shop.Application.Common;
using Xunit;

namespace Shop.UnitTests.Catalog;

public class PersianTextNormalizerTests
{
    [Theory]
    [InlineData("شير كاله", "شیر کاله")] // Arabic Yeh and Kaf -> Persian
    [InlineData("روغن سرخ‌كردنی طبيعت", "روغن سرخ‌کردنی طبیعت")] // Arabic Kaf & Yeh -> Persian
    [InlineData("گوجه\u200Cفرنگی", "گوجه\u200Cفرنگی")] // Preserves ZWNJ in base normalization
    [InlineData("خامه   صبحانه", "خامه صبحانه")] // Collapses extra spaces
    [InlineData("پنیر ۵۰۰ گرم", "پنیر 500 گرم")] // Persian digits to Latin
    [InlineData("ماست ٥٠٠ گرم", "ماست 500 گرم")] // Arabic digits to Latin
    public void Normalize_WithArabicAndPersianCharacters_ShouldNormalizeConsistently(string input, string expected)
    {
        var result = PersianTextNormalizer.Normalize(input);
        result.Should().Be(expected);
    }

    [Fact]
    public void GetSearchVariants_WithZwnj_ShouldIncludeSpaceAndCollapsedVariants()
    {
        var input = "گوجه\u200Cفرنگی";
        var variants = PersianTextNormalizer.GetSearchVariants(input);

        variants.Should().Contain("گوجه\u200Cفرنگی");
        variants.Should().Contain("گوجه فرنگی");
        variants.Should().Contain("گوجهفرنگی");
    }

    [Fact]
    public void GetSearchVariants_WithSpace_ShouldIncludeZwnjAndCollapsedVariants()
    {
        var input = "گوجه فرنگی";
        var variants = PersianTextNormalizer.GetSearchVariants(input);

        variants.Should().Contain("گوجه فرنگی");
        variants.Should().Contain("گوجه\u200Cفرنگی");
        variants.Should().Contain("گوجهفرنگی");
    }

    [Fact]
    public void GetSearchVariants_WithArabicCharacters_ShouldNormalizeBeforeVariantGeneration()
    {
        // "گوجه\u200Cفرنگي" has Arabic Yeh
        var input = "گوجه\u200Cفرنگي";
        var variants = PersianTextNormalizer.GetSearchVariants(input);

        variants.Should().Contain("گوجه\u200Cفرنگی"); // Normalized Persian
        variants.Should().Contain("گوجه فرنگی");
    }
}
