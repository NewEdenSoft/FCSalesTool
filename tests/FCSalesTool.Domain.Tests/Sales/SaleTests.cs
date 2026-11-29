using System.Globalization;
using FCSalesTool.Domain.Sales;

namespace FCSalesTool.Domain.Tests.Sales;

public sealed class SaleTests
{
    private static readonly DateTimeOffset Start = new(2025, 11, 24, 11, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset End = new(2025, 12, 2, 11, 0, 0, TimeSpan.Zero);

    [Fact]
    public void A_sale_records_what_was_announced()
    {
        var blackFriday = Guid.NewGuid();

        var sale = new Sale(
            "Black Friday 2025",
            Start,
            End,
            startIsApproximate: true,
            endIsApproximate: true,
            eventTagId: blackFriday,
            sourceUrl: "https://www.eveonline.com/news/view/black-friday-2025",
            notes: "End date taken from the store snapshot.");

        Assert.Equal("Black Friday 2025", sale.Title);
        Assert.Equal(Start, sale.StartsAt);
        Assert.Equal(End, sale.EndsAt);
        Assert.True(sale.StartIsApproximate);
        Assert.True(sale.EndIsApproximate);
        Assert.Equal(blackFriday, sale.EventTagId);
        Assert.Equal("https://www.eveonline.com/news/view/black-friday-2025", sale.SourceUrl);
        Assert.Equal("End date taken from the store snapshot.", sale.Notes);
    }

    [Fact]
    public void Only_a_title_and_a_start_are_needed_for_a_live_sale()
    {
        var sale = new Sale("Flash sale", Start);

        Assert.Null(sale.EndsAt);
        Assert.False(sale.StartIsApproximate);
        Assert.False(sale.EndIsApproximate);
        Assert.Null(sale.EventTagId);
        Assert.Null(sale.SourceUrl);
        Assert.Equal("", sale.Notes);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void A_sale_ends_after_it_starts(int minutesAfterStart)
    {
        Assert.Throws<ArgumentException>(
            () => new Sale("Black Friday 2025", Start, Start.AddMinutes(minutesAfterStart)));
    }

    [Fact]
    public void The_end_is_compared_as_an_instant_not_as_clock_time()
    {
        // 12:00 at +02:00 is 10:00 UTC, an hour before the start.
        var end = new DateTimeOffset(2025, 11, 24, 12, 0, 0, TimeSpan.FromHours(2));

        Assert.Throws<ArgumentException>(() => new Sale("Black Friday 2025", Start, end));
    }

    [Fact]
    public void Dates_are_kept_in_utc()
    {
        var cet = TimeSpan.FromHours(1);

        var sale = new Sale(
            "Black Friday 2025",
            new DateTimeOffset(2025, 11, 24, 12, 0, 0, cet),
            new DateTimeOffset(2025, 12, 2, 12, 0, 0, cet));

        Assert.Equal((Start, TimeSpan.Zero), (sale.StartsAt, sale.StartsAt.Offset));
        Assert.Equal((End, TimeSpan.Zero), (sale.EndsAt!.Value, sale.EndsAt.Value.Offset));
    }

    [Fact]
    public void An_end_that_is_not_known_cannot_be_approximate()
    {
        Assert.Throws<ArgumentException>(() => new Sale("Flash sale", Start, endIsApproximate: true));
    }

    [Theory]
    [InlineData("2025-11-24T10:59:59Z", false)] // not started
    [InlineData("2025-11-24T11:00:00Z", true)] // the moment it starts
    [InlineData("2025-11-28T00:00:00Z", true)]
    [InlineData("2025-12-02T10:59:59Z", true)]
    [InlineData("2025-12-02T11:00:00Z", false)] // the moment it ends
    [InlineData("2025-12-02T11:59:59+01:00", true)] // 10:59:59 UTC
    public void A_sale_is_active_from_its_start_until_its_end(string at, bool active)
    {
        var sale = new Sale("Black Friday 2025", Start, End);

        Assert.Equal(active, sale.IsActiveAt(DateTimeOffset.Parse(at, CultureInfo.InvariantCulture)));
    }

    [Fact]
    public void A_live_sale_stays_active_while_no_end_is_known()
    {
        var sale = new Sale("Flash sale", Start);

        Assert.False(sale.IsActiveAt(Start.AddSeconds(-1)));
        Assert.True(sale.IsActiveAt(Start.AddYears(5)));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void A_sale_needs_a_title(string title)
    {
        Assert.Throws<ArgumentException>(() => new Sale(title, Start));
    }

    [Fact]
    public void A_title_is_trimmed_and_has_a_maximum_length()
    {
        var longest = new string('a', Sale.TitleMaxLength);

        Assert.Equal("Flash sale", new Sale("  Flash sale ", Start).Title);
        Assert.Equal(longest, new Sale(longest, Start).Title);
        Assert.Throws<ArgumentException>(() => new Sale(longest + "a", Start));
    }

    // The source is shown as a link, so nothing but a web address will do.
    [Theory]
    [InlineData("eveonline.com/news")]
    [InlineData("/news/view/black-friday")]
    [InlineData("javascript:alert(1)")]
    [InlineData("ftp://eveonline.com/news")]
    public void A_source_is_a_web_address(string sourceUrl)
    {
        Assert.Throws<ArgumentException>(() => new Sale("Flash sale", Start, sourceUrl: sourceUrl));
    }

    [Fact]
    public void A_source_has_a_maximum_length()
    {
        var tooLong = "https://eveonline.com/" + new string('a', Sale.SourceUrlMaxLength);

        Assert.Throws<ArgumentException>(() => new Sale("Flash sale", Start, sourceUrl: tooLong));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void A_blank_source_means_there_is_none(string sourceUrl)
    {
        Assert.Null(new Sale("Flash sale", Start, sourceUrl: sourceUrl).SourceUrl);
    }
}
