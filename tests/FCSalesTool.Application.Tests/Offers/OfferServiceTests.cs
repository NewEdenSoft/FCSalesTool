using FCSalesTool.Application.Offers;
using FCSalesTool.Domain.Catalogue;
using FCSalesTool.Domain.Pricing;
using FCSalesTool.Domain.Sales;

namespace FCSalesTool.Application.Tests.Offers;

public sealed class OfferServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 6, 15, 12, 0, 0, TimeSpan.Zero);

    [Theory]
    // 12 months of 30 days.
    [InlineData(360, 120, 10)]
    [InlineData(30, 20, 20)]
    // A week costs 30/7 of its price per month.
    [InlineData(7, 7, 30)]
    public void Cost_per_month_is_the_price_of_30_days_of_Omega(int days, int price, int perMonth)
    {
        var product = Product("omega", Store.AccountStore, ProductContent.Of(ContentType.OmegaDays, days));
        product.AddListPrice(new Money(price, Currency.EUR), new DateOnly(2020, 1, 1));

        var offer = Assert.Single(OfferService.OffersFor([product], PriceSet.Now(Now, []), Currency.EUR));

        Assert.Equal(new Money(perMonth, Currency.EUR), offer.CostPerMonth);
    }

    [Fact]
    public void An_offer_without_Omega_time_has_no_cost_per_month()
    {
        var plex = Product("plex-500", Store.AccountStore, ProductContent.Of(ContentType.Plex, 500));
        plex.AddListPrice(new Money(20m, Currency.USD), new DateOnly(2020, 1, 1));

        var offer = Assert.Single(OfferService.OffersFor([plex], PriceSet.Now(Now, []), Currency.USD));

        Assert.Null(offer.CostPerMonth);
    }

    [Fact]
    public void An_offer_that_also_holds_PLEX_has_no_cost_per_month_while_that_PLEX_is_not_valued()
    {
        var bundle = Product(
            "bundle",
            Store.AccountStore,
            ProductContent.Of(ContentType.OmegaDays, 30),
            ProductContent.Of(ContentType.Plex, 500));
        bundle.AddListPrice(new Money(30m, Currency.USD), new DateOnly(2020, 1, 1));

        var offer = Assert.Single(OfferService.OffersFor([bundle], PriceSet.Now(Now, []), Currency.USD));

        Assert.Null(offer.CostPerMonth);
    }

    [Fact]
    public void In_the_New_Eden_Store_a_running_sale_replaces_the_PLEX_list_price()
    {
        var omega = Product("nes-omega", Store.NewEdenStore, ProductContent.Of(ContentType.OmegaDays, 60));
        omega.AddListPrice(new Money(1000m, Currency.PLEX), new DateOnly(2020, 1, 1));
        var sale = new Sale("NES sale", Now.AddDays(-1), Now.AddDays(1));
        sale.AddItem(omega, new Money(800m, Currency.PLEX));

        var during = Assert.Single(OfferService.OffersFor([omega], PriceSet.Now(Now, [sale]), Currency.PLEX));
        var after = Assert.Single(OfferService.OffersFor([omega], PriceSet.Now(Now.AddDays(2), [sale]), Currency.PLEX));

        Assert.Equal(new Money(800m, Currency.PLEX), during.Price);
        Assert.Equal(new Money(400m, Currency.PLEX), during.CostPerMonth);
        Assert.Equal(new Money(1000m, Currency.PLEX), after.Price);
    }

    [Fact]
    public void Of_two_running_sales_with_the_same_price_the_one_that_started_last_counts()
    {
        var omega = Product("omega", Store.AccountStore, ProductContent.Of(ContentType.OmegaDays, 30));
        var older = new Sale("Older", Now.AddDays(-5), Now.AddDays(1));
        older.AddItem(omega, new Money(15m, Currency.USD), [ProductContent.Of(ContentType.OmegaDays, 1)]);
        var newer = new Sale("Newer", Now.AddDays(-1), Now.AddDays(1));
        newer.AddItem(omega, new Money(15m, Currency.USD), [ProductContent.Of(ContentType.OmegaDays, 2)]);

        // Whichever order the sales come in.
        foreach (var sales in new[] { new[] { older, newer }, [newer, older] })
        {
            var offer = Assert.Single(OfferService.OffersFor([omega], PriceSet.Now(Now, sales), Currency.USD));

            // The product's own days and that sale's bonus.
            Assert.Equal(32, offer.OmegaDays);
        }
    }

    private static Product Product(string slug, Store store, params ProductContent[] contents) =>
        new(slug, slug, store, ProductKind.Other, contents);
}
