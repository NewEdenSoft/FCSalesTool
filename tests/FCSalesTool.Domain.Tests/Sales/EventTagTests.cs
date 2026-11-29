using FCSalesTool.Domain.Sales;

namespace FCSalesTool.Domain.Tests.Sales;

public sealed class EventTagTests
{
    [Fact]
    public void An_event_tag_names_an_occasion_and_the_month_it_usually_falls_in()
    {
        var tag = new EventTag("  Black Friday ", typicalMonth: 11);

        Assert.Equal(("Black Friday", 11), (tag.Name, tag.TypicalMonth));
    }

    [Fact]
    public void An_occasion_need_not_have_a_usual_month()
    {
        Assert.Null(new EventTag("Other").TypicalMonth);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(13)]
    [InlineData(-1)]
    public void A_usual_month_is_one_of_the_twelve(int month)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new EventTag("Black Friday", month));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void An_event_tag_needs_a_name(string name)
    {
        Assert.Throws<ArgumentException>(() => new EventTag(name));
    }

    [Fact]
    public void A_name_has_a_maximum_length()
    {
        var longest = new string('a', EventTag.NameMaxLength);

        Assert.Equal(longest, new EventTag(longest).Name);
        Assert.Throws<ArgumentException>(() => new EventTag(longest + "a"));
    }
}
