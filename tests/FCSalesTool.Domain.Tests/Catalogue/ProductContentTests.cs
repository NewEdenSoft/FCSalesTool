using FCSalesTool.Domain.Catalogue;

namespace FCSalesTool.Domain.Tests.Catalogue;

public sealed class ProductContentTests
{
    [Fact]
    public void An_accelerator_keeps_its_attribute_bonus_and_duration()
    {
        var content = ProductContent.Accelerator(quantity: 2, attributeBonus: 12, durationHours: 24);

        Assert.Equal(ContentType.Accelerator, content.ContentType);
        Assert.Equal(2, content.Quantity);
        Assert.Equal(12, content.AttributeBonus);
        Assert.Equal(24, content.DurationHours);
    }

    [Fact]
    public void Other_contents_have_no_accelerator_figures()
    {
        var content = ProductContent.Of(ContentType.SkillPoints, 500_000);

        Assert.Null(content.AttributeBonus);
        Assert.Null(content.DurationHours);
    }

    [Fact]
    public void An_accelerator_cannot_be_added_without_its_figures()
    {
        Assert.Throws<ArgumentException>(() => ProductContent.Of(ContentType.Accelerator, 1));
    }

    [Theory]
    [InlineData(0, 12, 24)]
    [InlineData(1, 0, 24)]
    [InlineData(1, 12, 0)]
    [InlineData(-1, 12, 24)]
    public void An_accelerator_needs_a_positive_quantity_bonus_and_duration(int quantity, int attributeBonus, int durationHours)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => ProductContent.Accelerator(quantity, attributeBonus, durationHours));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-30)]
    public void A_content_needs_a_positive_quantity(int quantity)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ProductContent.Of(ContentType.OmegaDays, quantity));
    }
}
