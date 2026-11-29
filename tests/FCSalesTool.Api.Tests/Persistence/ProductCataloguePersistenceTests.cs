using FCSalesTool.Domain.Catalogue;
using FCSalesTool.Domain.Pricing;
using FCSalesTool.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace FCSalesTool.Api.Tests.Persistence;

public sealed class ProductCataloguePersistenceTests : IDisposable
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    public ProductCataloguePersistenceTests()
    {
        _connection.Open();
        using var db = CreateContext();
        db.Database.EnsureCreated();
    }

    public void Dispose() => _connection.Dispose();

    [Fact]
    public void A_product_is_loaded_with_its_contents_and_list_prices()
    {
        var product = new Product(
            "starter-pack",
            "Starter Pack",
            Store.AccountStore,
            ProductKind.StarterPack,
            [
                ProductContent.Of(ContentType.OmegaDays, 30),
                ProductContent.Accelerator(quantity: 2, attributeBonus: 12, durationHours: 24),
            ],
            purchaseLimitPerAccount: 1);
        product.IsActive = false;
        product.AddListPrice(new Money(4.978351234567m, Currency.USD), new(2024, 1, 1), new(2024, 12, 31));
        product.AddListPrice(new Money(5.99m, Currency.USD), new(2025, 1, 1));
        Save(product);

        using var reader = CreateContext();
        var loaded = reader.Products.Single();

        Assert.Equal(
            (product.Id, "starter-pack", "Starter Pack", Store.AccountStore, ProductKind.StarterPack, false, 1),
            (loaded.Id, loaded.Slug, loaded.Name, loaded.Store, loaded.Kind, loaded.IsActive,
                loaded.PurchaseLimitPerAccount));
        Assert.Equal(
            [(ContentType.OmegaDays, 30, null, null), (ContentType.Accelerator, 2, 12, 24)],
            loaded.Contents.Select(c => (c.ContentType, c.Quantity, c.AttributeBonus, c.DurationHours)));
        Assert.Equal(
            [
                (product.Id, new Money(4.978351234567m, Currency.USD), new DateOnly(2024, 1, 1), new DateOnly(2024, 12, 31)),
                (product.Id, new Money(5.99m, Currency.USD), new DateOnly(2025, 1, 1), (DateOnly?)null),
            ],
            loaded.ListPrices.OrderBy(p => p.ValidFrom)
                .Select(p => (p.ProductId, p.Price, p.ValidFrom, p.ValidTo)));
    }

    [Fact]
    public void A_new_eden_store_product_keeps_its_plex_price()
    {
        var product = Omega("nes-omega-1-month", Store.NewEdenStore);
        product.AddListPrice(new Money(500m, Currency.PLEX), new(2025, 1, 1));
        Save(product);

        using var reader = CreateContext();
        var loaded = reader.Products.Single();

        Assert.Equal(
            new Money(500m, Currency.PLEX),
            loaded.ListPriceOn(Currency.PLEX, new(2025, 6, 1))?.Price);
    }

    [Fact]
    public void A_saved_product_still_rejects_overlapping_list_prices()
    {
        var product = Omega("omega-1-month");
        product.AddListPrice(new Money(14.95m, Currency.USD), new(2025, 1, 1));
        Save(product);

        using var db = CreateContext();
        var loaded = db.Products.Single();

        Assert.Throws<ListPriceOverlapException>(
            () => loaded.AddListPrice(new Money(19.99m, Currency.USD), new(2026, 1, 1)));
    }

    [Fact]
    public void A_list_price_can_be_added_to_a_saved_product()
    {
        Save(Omega("omega-1-month"));
        using (var db = CreateContext())
        {
            db.Products.Single().AddListPrice(new Money(14.95m, Currency.EUR), new(2025, 1, 1));
            db.SaveChanges();
        }

        using var reader = CreateContext();

        Assert.Equal(new Money(14.95m, Currency.EUR), reader.ListPrices.Single().Price);
    }

    [Fact]
    public void The_same_content_can_be_given_to_two_products()
    {
        var month = ProductContent.Of(ContentType.OmegaDays, 30);
        Save(
            new Product("omega-1-month", "1 month Omega", Store.AccountStore, ProductKind.OmegaSub, [month]),
            new Product("nes-omega-1-month", "1 month Omega", Store.NewEdenStore, ProductKind.OmegaSub, [month]));

        using var reader = CreateContext();

        Assert.All(reader.Products.ToList(), p => Assert.Equal(30, Assert.Single(p.Contents).Quantity));
    }

    [Fact]
    public void Two_products_cannot_have_the_same_slug()
    {
        Save(Omega("omega-1-month"));

        Assert.Throws<DbUpdateException>(() => Save(Omega("omega-1-month")));
    }

    [Fact]
    public void PostgreSQL_indexes_list_prices_by_product_currency_and_start_date()
    {
        // The migrations, not the model, hold this index. Generating their script needs no server.
        using var db = new AppDbContext(
            new DbContextOptionsBuilder<AppDbContext>().UseNpgsql("Host=unused").Options);

        var script = db.GetService<IMigrator>().GenerateScript();

        Assert.Contains("ON \"ListPrices\" (\"ProductId\", \"Price_Currency\", \"ValidFrom\");", script);
    }

    private static Product Omega(string slug, Store store = Store.AccountStore) =>
        new(slug, "1 month Omega", store, ProductKind.OmegaSub, [ProductContent.Of(ContentType.OmegaDays, 30)]);

    private void Save(params Product[] products)
    {
        using var db = CreateContext();
        db.Products.AddRange(products);
        db.SaveChanges();
    }

    private AppDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options);
}
