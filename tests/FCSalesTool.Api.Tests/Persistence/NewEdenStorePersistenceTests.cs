using FCSalesTool.Application.Offers;
using FCSalesTool.Domain.Catalogue;
using FCSalesTool.Domain.Pricing;
using FCSalesTool.Domain.Sales;
using FCSalesTool.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace FCSalesTool.Api.Tests.Persistence;

public sealed class NewEdenStorePersistenceTests : IDisposable
{
    private static readonly DateTimeOffset SaleStart = new(2025, 11, 24, 11, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset SaleEnd = new(2025, 12, 2, 11, 0, 0, TimeSpan.Zero);

    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    public NewEdenStorePersistenceTests()
    {
        _connection.Open();
        using var db = CreateContext();
        db.Database.EnsureCreated();
    }

    public void Dispose() => _connection.Dispose();

    [Fact]
    public void Saved_prices_give_the_PLEX_price_on_a_date_with_a_sale_price_replacing_the_list_price()
    {
        var omega = new Product(
            "nes-omega-1-month", "1 month Omega", Store.NewEdenStore, ProductKind.OmegaSub,
            [ProductContent.Of(ContentType.OmegaDays, 30)]);
        omega.AddListPrice(new Money(500m, Currency.PLEX), new DateOnly(2025, 1, 1));
        var sale = new Sale("Black Friday 2025", SaleStart, SaleEnd);
        sale.AddItem(omega, new Money(400m, Currency.PLEX));
        using (var db = CreateContext())
        {
            db.Add(omega);
            db.Add(sale);
            db.SaveChanges();
        }

        using var reader = CreateContext();
        var products = reader.Products.ToList();
        var sales = reader.Sales.ToList();

        Assert.Equal(new Money(400m, Currency.PLEX), PriceOn(SaleStart.AddDays(1)));
        Assert.Equal(new Money(500m, Currency.PLEX), PriceOn(SaleEnd));

        Money PriceOn(DateTimeOffset at) =>
            Assert.Single(OfferService.OffersFor(products, PriceSet.Now(at, sales), Currency.PLEX)).Price;
    }

    private AppDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options);
}
