using System.Globalization;
using FCSalesTool.Application.Offers;
using FCSalesTool.Domain.Catalogue;
using FCSalesTool.Domain.Pricing;
using FCSalesTool.Domain.Sales;

namespace FCSalesTool.Application.Tests.Offers;

/// <summary>What a New Eden Store product costs in PLEX on a given date (docs/PLAN.md §3.3).</summary>
public sealed class NewEdenStoreOfferTests
{
    // The list price is 500 PLEX through 2025 and 550 from 2026. A sale asks 400 from 24 Nov to 2 Dec 2025, 11:00 UTC.
    [Theory]
    [InlineData("2024-12-31T23:59:59Z", null)] // before the first price
    [InlineData("2025-01-01T00:00:00Z", 500)]
    [InlineData("2025-11-24T10:59:59Z", 500)] // the sale is about to start
    [InlineData("2025-11-24T11:00:00Z", 400)]
    [InlineData("2025-12-02T10:59:59Z", 400)]
    [InlineData("2025-12-02T11:00:00Z", 500)] // the sale is over
    [InlineData("2025-12-31T23:59:59Z", 500)] // the last day of the first list price
    [InlineData("2026-01-01T00:00:00Z", 550)]
    [InlineData("2026-01-01T01:00:00+02:00", 500)] // still 31 December in UTC
    public void The_PLEX_price_on_a_date_is_the_sale_price_during_a_sale_and_otherwise_the_list_price(
        string at, int? plex)
    {
        var omega = NesOmega();
        omega.AddListPrice(Plex(500), new DateOnly(2025, 1, 1), new DateOnly(2025, 12, 31));
        omega.AddListPrice(Plex(550), new DateOnly(2026, 1, 1));

        var offers = OffersAt(at, omega, [BlackFriday(omega, 400)]);

        Assert.Equal(plex is { } price ? [Plex(price)] : [], offers.Select(o => o.Price));
    }

    [Theory]
    [InlineData("2025-11-24T10:59:59Z", null)]
    [InlineData("2025-11-24T11:00:00Z", 400)]
    [InlineData("2025-12-02T11:00:00Z", null)]
    public void A_New_Eden_Store_product_without_a_list_price_has_a_PLEX_price_only_during_a_sale(string at, int? plex)
    {
        var omega = NesOmega();

        var offers = OffersAt(at, omega, [BlackFriday(omega, 400)]);

        Assert.Equal(plex is { } price ? [Plex(price)] : [], offers.Select(o => o.Price));
    }

    [Fact]
    public void Offers_in_PLEX_are_New_Eden_Store_products_and_offers_in_real_money_are_Account_store_products()
    {
        // The same pack in both stores is two products.
        var nes = NesOmega();
        nes.AddListPrice(Plex(500), new DateOnly(2025, 1, 1));
        var account = new Product(
            "omega-1-month", "1 month Omega", Store.AccountStore, ProductKind.OmegaSub,
            [ProductContent.Of(ContentType.OmegaDays, 30)]);
        account.AddListPrice(new Money(20m, Currency.USD), new DateOnly(2025, 1, 1));
        var prices = PriceSet.Now(Moment("2025-06-15T12:00:00Z"), []);

        var inPlex = OfferService.OffersFor([account, nes], prices, Currency.PLEX);
        var inUsd = OfferService.OffersFor([account, nes], prices, Currency.USD);

        Assert.Equal(Store.NewEdenStore, Assert.Single(inPlex).Product.Store);
        Assert.Equal(Store.AccountStore, Assert.Single(inUsd).Product.Store);
    }

    private static IReadOnlyList<Offer> OffersAt(string at, Product product, IEnumerable<Sale> sales) =>
        OfferService.OffersFor([product], PriceSet.Now(Moment(at), sales), Currency.PLEX);

    private static DateTimeOffset Moment(string at) => DateTimeOffset.Parse(at, CultureInfo.InvariantCulture);

    private static Product NesOmega() =>
        new("nes-omega-1-month", "1 month Omega", Store.NewEdenStore, ProductKind.OmegaSub,
            [ProductContent.Of(ContentType.OmegaDays, 30)]);

    private static Sale BlackFriday(Product product, int plex)
    {
        var sale = new Sale(
            "Black Friday 2025", Moment("2025-11-24T11:00:00Z"), Moment("2025-12-02T11:00:00Z"));
        sale.AddItem(product, Plex(plex));
        return sale;
    }

    private static Money Plex(int amount) => new(amount, Currency.PLEX);
}
