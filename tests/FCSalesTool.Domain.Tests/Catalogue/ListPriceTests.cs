using FCSalesTool.Domain.Catalogue;
using FCSalesTool.Domain.Pricing;

namespace FCSalesTool.Domain.Tests.Catalogue;

public sealed class ListPriceTests
{
    [Fact]
    public void The_list_price_on_a_date_is_the_one_whose_range_covers_it()
    {
        var product = OmegaSub();
        product.AddListPrice(Usd(14.95m), validFrom: Date(2024, 1, 1), validTo: Date(2024, 12, 31));
        product.AddListPrice(Usd(19.99m), validFrom: Date(2025, 1, 1));

        Assert.Equal(Usd(14.95m), product.ListPriceOn(Currency.USD, Date(2024, 6, 15))?.Price);
        Assert.Equal(Usd(19.99m), product.ListPriceOn(Currency.USD, Date(2025, 6, 15))?.Price);
    }

    [Fact]
    public void Both_ends_of_a_range_are_part_of_it()
    {
        var product = OmegaSub();
        product.AddListPrice(Usd(14.95m), Date(2024, 3, 1), Date(2024, 3, 31));

        Assert.Equal(Usd(14.95m), product.ListPriceOn(Currency.USD, Date(2024, 3, 1))?.Price);
        Assert.Equal(Usd(14.95m), product.ListPriceOn(Currency.USD, Date(2024, 3, 31))?.Price);
        Assert.Null(product.ListPriceOn(Currency.USD, Date(2024, 2, 29)));
        Assert.Null(product.ListPriceOn(Currency.USD, Date(2024, 4, 1)));
    }

    [Fact]
    public void A_price_without_an_end_date_still_applies_years_later()
    {
        var product = OmegaSub();
        product.AddListPrice(Usd(19.99m), Date(2025, 1, 1));

        Assert.Equal(Usd(19.99m), product.ListPriceOn(Currency.USD, Date(2040, 1, 1))?.Price);
    }

    [Fact]
    public void Each_currency_has_its_own_list_price()
    {
        var product = OmegaSub();
        product.AddListPrice(Usd(19.99m), Date(2025, 1, 1));
        product.AddListPrice(new Money(17.99m, Currency.EUR), Date(2025, 1, 1));

        Assert.Equal(new Money(17.99m, Currency.EUR), product.ListPriceOn(Currency.EUR, Date(2025, 6, 1))?.Price);
        Assert.Equal(Usd(19.99m), product.ListPriceOn(Currency.USD, Date(2025, 6, 1))?.Price);
    }

    [Fact]
    public void A_product_without_a_list_price_in_a_currency_has_none_on_any_date()
    {
        var product = OmegaSub();
        product.AddListPrice(Usd(19.99m), Date(2025, 1, 1));

        Assert.Null(product.ListPriceOn(Currency.EUR, Date(2025, 6, 1)));
    }

    // The existing price covers 10–20 March 2025.
    [Theory]
    [InlineData("2025-03-10", "2025-03-20")] // the same range
    [InlineData("2025-03-12", "2025-03-18")] // inside it
    [InlineData("2025-03-01", "2025-03-31")] // around it
    [InlineData("2025-03-01", "2025-03-10")] // ends on its first day
    [InlineData("2025-03-20", "2025-03-31")] // starts on its last day
    [InlineData("2025-03-01", null)] // open-ended from before
    [InlineData("2025-03-15", null)] // open-ended from inside
    public void A_range_that_shares_a_day_with_another_in_the_same_currency_is_rejected(string from, string? to)
    {
        var product = OmegaSub();
        product.AddListPrice(Usd(14.95m), Date(2025, 3, 10), Date(2025, 3, 20));

        Assert.Throws<ListPriceOverlapException>(
            () => product.AddListPrice(Usd(19.99m), DateOnly.Parse(from), to is null ? null : DateOnly.Parse(to)));
        Assert.Equal(Usd(14.95m), Assert.Single(product.ListPrices).Price);
    }

    [Theory]
    [InlineData("2030-01-01", "2030-12-31")]
    [InlineData("2030-01-01", null)]
    public void An_open_ended_price_blocks_every_later_range(string from, string? to)
    {
        var product = OmegaSub();
        product.AddListPrice(Usd(14.95m), Date(2025, 3, 10));

        Assert.Throws<ListPriceOverlapException>(
            () => product.AddListPrice(Usd(19.99m), DateOnly.Parse(from), to is null ? null : DateOnly.Parse(to)));
    }

    [Fact]
    public void Ranges_may_follow_each_other_day_by_day_in_any_order()
    {
        var product = OmegaSub();
        product.AddListPrice(Usd(19.99m), Date(2025, 3, 1));
        product.AddListPrice(Usd(12.95m), Date(2025, 1, 1), Date(2025, 1, 31));
        product.AddListPrice(Usd(14.95m), Date(2025, 2, 1), Date(2025, 2, 28));

        Assert.Equal(3, product.ListPrices.Count);
        Assert.Equal(Usd(12.95m), product.ListPriceOn(Currency.USD, Date(2025, 1, 31))?.Price);
        Assert.Equal(Usd(14.95m), product.ListPriceOn(Currency.USD, Date(2025, 2, 1))?.Price);
        Assert.Equal(Usd(19.99m), product.ListPriceOn(Currency.USD, Date(2025, 3, 1))?.Price);
    }

    [Fact]
    public void A_price_can_apply_for_a_single_day()
    {
        var product = OmegaSub();
        product.AddListPrice(Usd(14.95m), Date(2025, 3, 10), Date(2025, 3, 10));

        Assert.Equal(Usd(14.95m), product.ListPriceOn(Currency.USD, Date(2025, 3, 10))?.Price);
    }

    [Fact]
    public void A_range_cannot_end_before_it_starts()
    {
        var product = OmegaSub();

        Assert.Throws<ArgumentException>(
            () => product.AddListPrice(Usd(14.95m), Date(2025, 3, 10), Date(2025, 3, 9)));
        Assert.Empty(product.ListPrices);
    }

    private static Product OmegaSub() =>
        new("omega-1-month", "1 month Omega", Store.AccountStore, ProductKind.OmegaSub,
            [ProductContent.Of(ContentType.OmegaDays, 30)]);

    private static Money Usd(decimal amount) => new(amount, Currency.USD);

    private static DateOnly Date(int year, int month, int day) => new(year, month, day);
}
