using FCSalesTool.Domain.Catalogue;
using FCSalesTool.Domain.Pricing;

namespace FCSalesTool.Domain.Tests.Catalogue;

/// <summary>Which prices a product may have in each store (ADR 0005).</summary>
public sealed class StorePricingTests
{
    [Theory]
    [InlineData(Store.AccountStore, Currency.EUR, true)]
    [InlineData(Store.AccountStore, Currency.USD, true)]
    [InlineData(Store.AccountStore, Currency.PLEX, false)]
    [InlineData(Store.NewEdenStore, Currency.EUR, false)]
    [InlineData(Store.NewEdenStore, Currency.USD, false)]
    [InlineData(Store.NewEdenStore, Currency.PLEX, true)]
    public void A_store_fixes_which_currencies_it_sells_in(Store store, Currency currency, bool sells)
    {
        Assert.Equal(sells, store.SellsIn(currency));
    }

    [Fact]
    public void A_new_eden_store_product_has_its_list_price_in_plex()
    {
        var product = ProductIn(Store.NewEdenStore);

        product.AddListPrice(new Money(500m, Currency.PLEX), new DateOnly(2025, 1, 1));

        Assert.Equal(
            new Money(500m, Currency.PLEX),
            product.ListPriceOn(Currency.PLEX, new DateOnly(2025, 6, 1))?.Price);
    }

    [Theory]
    [InlineData(Store.AccountStore, Currency.PLEX)]
    [InlineData(Store.NewEdenStore, Currency.EUR)]
    [InlineData(Store.NewEdenStore, Currency.USD)]
    public void A_list_price_in_a_currency_the_store_does_not_sell_in_is_rejected(Store store, Currency currency)
    {
        var product = ProductIn(store);

        Assert.Throws<ArgumentException>(
            () => product.AddListPrice(new Money(500m, currency), new DateOnly(2025, 1, 1)));
        Assert.Empty(product.ListPrices);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-14.95)]
    public void A_list_price_is_more_than_nothing(double amount)
    {
        var product = ProductIn(Store.AccountStore);

        Assert.Throws<ArgumentOutOfRangeException>(
            () => product.AddListPrice(new Money((decimal)amount, Currency.USD), new DateOnly(2025, 1, 1)));
    }

    [Fact]
    public void Plex_cannot_be_split_so_a_plex_price_is_a_whole_number()
    {
        var product = ProductIn(Store.NewEdenStore);

        Assert.Throws<ArgumentException>(
            () => product.AddListPrice(new Money(499.5m, Currency.PLEX), new DateOnly(2025, 1, 1)));
    }

    private static Product ProductIn(Store store) =>
        new("omega-1-month", "1 month Omega", store, ProductKind.OmegaSub,
            [ProductContent.Of(ContentType.OmegaDays, 30)]);
}
