using FCSalesTool.Domain.Pricing;
using FCSalesTool.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace FCSalesTool.Api.Tests.Persistence;

/// <summary><see cref="Money"/> on an entity of the app's DbContext. The entity exists only in these tests.</summary>
public sealed class MoneyMappingTests : IDisposable
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    public MoneyMappingTests()
    {
        _connection.Open();
        using var db = CreateContext();
        db.Database.EnsureCreated();
    }

    public void Dispose() => _connection.Dispose();

    [Fact]
    public void A_price_is_saved_and_loaded_with_full_precision()
    {
        var price = new Money(4.978351234567m, Currency.USD);
        using (var db = CreateContext())
        {
            db.Things.Add(new PricedThing { Price = price });
            db.SaveChanges();
        }

        using var reader = CreateContext();

        Assert.Equal(price, reader.Things.Single().Price);
    }

    [Fact]
    public void An_optional_price_can_be_empty_or_set()
    {
        using (var db = CreateContext())
        {
            db.Things.Add(new PricedThing { Price = new Money(1m, Currency.EUR) });
            db.Things.Add(new PricedThing { Price = new Money(2m, Currency.EUR), Limit = new Money(50m, Currency.EUR) });
            db.SaveChanges();
        }

        using var reader = CreateContext();

        Assert.Equal(
            [null, new Money(50m, Currency.EUR)],
            reader.Things.OrderBy(t => t.Id).AsEnumerable().Select(t => t.Limit));
    }

    [Fact]
    public void PostgreSQL_stores_the_amount_unrounded_and_the_currency_as_its_code()
    {
        // Generating the script needs no server.
        using var db = new PricedContext(new DbContextOptionsBuilder<AppDbContext>().UseNpgsql("Host=unused").Options);

        var schema = db.Database.GenerateCreateScript();

        Assert.Contains("\"Price_Amount\" numeric NOT NULL", schema);
        Assert.Contains("\"Price_Currency\" character varying(4) NOT NULL", schema); // fits "PLEX"
        Assert.Contains("\"Limit_Amount\" numeric,", schema);
        Assert.Contains("\"Limit_Currency\" character varying(4),", schema);
    }

    private PricedContext CreateContext() =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options);

    private sealed class PricedContext(DbContextOptions<AppDbContext> options) : AppDbContext(options)
    {
        public DbSet<PricedThing> Things => Set<PricedThing>();
    }

    private sealed class PricedThing
    {
        public int Id { get; set; }

        public required Money Price { get; set; }

        public Money? Limit { get; set; }
    }
}
