using FCSalesTool.Domain.Catalogue;
using FCSalesTool.Domain.Pricing;
using FCSalesTool.Domain.Sales;

namespace FCSalesTool.Domain.Tests.Sales;

public sealed class SaleItemTests
{
    [Fact]
    public void A_sale_item_is_a_product_and_its_price_in_a_sale()
    {
        var sale = BlackFriday();
        var product = PlexPack();

        var item = sale.AddItem(product, Usd(14.99m));

        Assert.Same(item, Assert.Single(sale.Items));
        Assert.Equal((sale.Id, product.Id, Usd(14.99m)), (item.SaleId, item.ProductId, item.Price));
        Assert.Empty(item.BonusContents);
    }

    [Fact]
    public void A_sale_item_can_add_bonus_contents_for_the_sale()
    {
        var sale = BlackFriday();
        var product = PlexPack();

        var item = sale.AddItem(
            product,
            Usd(19.99m),
            [ProductContent.Of(ContentType.Plex, 50), ProductContent.Of(ContentType.Cosmetic, 1)]);

        Assert.Equal(
            [(ContentType.Plex, 50), (ContentType.Cosmetic, 1)],
            item.BonusContents.Select(c => (c.ContentType, c.Quantity)));
        // The product itself is unchanged.
        Assert.Equal(500, Assert.Single(product.Contents).Quantity);
    }

    [Fact]
    public void Changing_the_list_it_was_made_from_does_not_change_a_sale_items_bonus_contents()
    {
        List<ProductContent> bonus = [ProductContent.Of(ContentType.Plex, 50)];
        var item = BlackFriday().AddItem(PlexPack(), Usd(19.99m), bonus);

        bonus.Add(ProductContent.Of(ContentType.Cosmetic, 1));

        Assert.Single(item.BonusContents);
    }

    [Fact]
    public void A_product_appears_at_most_once_per_currency_in_a_sale()
    {
        var sale = BlackFriday();
        var product = PlexPack();
        sale.AddItem(product, Usd(14.99m));

        Assert.Throws<DuplicateSaleItemException>(() => sale.AddItem(product, Usd(12.99m)));
        Assert.Equal(Usd(14.99m), Assert.Single(sale.Items).Price);
    }

    [Fact]
    public void A_product_can_be_in_a_sale_once_in_each_currency()
    {
        var sale = BlackFriday();
        var product = PlexPack();

        sale.AddItem(product, Usd(14.99m));
        sale.AddItem(product, Eur(13.99m));

        Assert.Equal([Usd(14.99m), Eur(13.99m)], sale.Items.Select(i => i.Price));
    }

    [Fact]
    public void Different_products_can_be_discounted_in_one_currency()
    {
        var sale = BlackFriday();

        sale.AddItem(PlexPack(), Usd(14.99m));
        sale.AddItem(PlexPack("plex-1000"), Usd(27.99m));

        Assert.Equal(2, sale.Items.Count);
    }

    [Fact]
    public void The_same_product_can_be_in_two_sales()
    {
        var product = PlexPack();

        BlackFriday().AddItem(product, Usd(14.99m));
        var christmas = new Sale("Christmas 2025", new DateTimeOffset(2025, 12, 18, 11, 0, 0, TimeSpan.Zero));

        christmas.AddItem(product, Usd(15.99m));

        Assert.Single(christmas.Items);
    }

    [Fact]
    public void A_new_eden_store_product_is_discounted_in_plex()
    {
        var item = BlackFriday().AddItem(NewEdenOmega(), new Money(400m, Currency.PLEX));

        Assert.Equal(new Money(400m, Currency.PLEX), item.Price);
    }

    [Theory]
    [InlineData(Store.AccountStore, Currency.PLEX)]
    [InlineData(Store.NewEdenStore, Currency.USD)]
    [InlineData(Store.NewEdenStore, Currency.EUR)]
    public void A_sale_price_in_a_currency_the_store_does_not_sell_in_is_rejected(Store store, Currency currency)
    {
        var sale = BlackFriday();
        var product = store == Store.AccountStore ? PlexPack() : NewEdenOmega();

        Assert.Throws<ArgumentException>(() => sale.AddItem(product, new Money(400m, currency)));
        Assert.Empty(sale.Items);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-14.99)]
    public void A_sale_price_is_more_than_nothing(double amount)
    {
        var sale = BlackFriday();

        Assert.Throws<ArgumentOutOfRangeException>(() => sale.AddItem(PlexPack(), Usd((decimal)amount)));
        Assert.Empty(sale.Items);
    }

    [Fact]
    public void A_plex_sale_price_is_a_whole_number()
    {
        var sale = BlackFriday();

        Assert.Throws<ArgumentException>(
            () => sale.AddItem(NewEdenOmega(), new Money(399.5m, Currency.PLEX)));
        Assert.Empty(sale.Items);
    }

    // CCP calls it a sale, so it is recorded, cheaper or not.
    [Fact]
    public void A_sale_price_need_not_be_below_the_list_price()
    {
        var product = PlexPack();
        product.AddListPrice(Usd(19.99m), new DateOnly(2025, 1, 1));

        var item = BlackFriday().AddItem(product, Usd(24.99m));

        Assert.Equal(Usd(24.99m), item.Price);
    }

    private static Sale BlackFriday() =>
        new(
            "Black Friday 2025",
            new DateTimeOffset(2025, 11, 24, 11, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2025, 12, 2, 11, 0, 0, TimeSpan.Zero));

    private static Product PlexPack(string slug = "plex-500") =>
        new(slug, "500 PLEX", Store.AccountStore, ProductKind.PlexPack, [ProductContent.Of(ContentType.Plex, 500)]);

    private static Product NewEdenOmega() =>
        new("nes-omega-1-month", "1 month Omega", Store.NewEdenStore, ProductKind.OmegaSub,
            [ProductContent.Of(ContentType.OmegaDays, 30)]);

    private static Money Usd(decimal amount) => new(amount, Currency.USD);

    private static Money Eur(decimal amount) => new(amount, Currency.EUR);
}
