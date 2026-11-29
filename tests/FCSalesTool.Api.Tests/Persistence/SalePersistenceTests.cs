using System.Globalization;
using FCSalesTool.Domain.Catalogue;
using FCSalesTool.Domain.Pricing;
using FCSalesTool.Domain.Sales;
using FCSalesTool.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace FCSalesTool.Api.Tests.Persistence;

public sealed class SalePersistenceTests : IDisposable
{
    private static readonly DateTimeOffset Start = new(2025, 11, 24, 11, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset End = new(2025, 12, 2, 11, 0, 0, TimeSpan.Zero);

    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    public SalePersistenceTests()
    {
        _connection.Open();
        using var db = CreateContext();
        db.Database.EnsureCreated();
    }

    public void Dispose() => _connection.Dispose();

    [Fact]
    public void A_sale_is_loaded_with_its_items_and_their_bonus_contents()
    {
        var pack = PlexPack();
        var tag = new EventTag("Capsuleer Day", typicalMonth: 5);
        var sale = new Sale(
            "Black Friday 2025",
            new DateTimeOffset(2025, 11, 24, 12, 0, 0, TimeSpan.FromHours(1)),
            End,
            startIsApproximate: true,
            endIsApproximate: true,
            eventTagId: tag.Id,
            sourceUrl: "https://www.eveonline.com/news",
            notes: "From the store snapshot.");
        sale.AddItem(pack, new Money(14.978351234567m, Currency.USD));
        sale.AddItem(
            pack,
            new Money(13.99m, Currency.EUR),
            [ProductContent.Of(ContentType.Plex, 50), ProductContent.Accelerator(1, 12, 24)]);
        Save(db =>
        {
            db.Add(pack);
            db.Add(tag);
            db.Add(sale);
        });

        using var reader = CreateContext();
        var loaded = reader.Sales.Single();

        Assert.Equal(
            (sale.Id, "Black Friday 2025", Start, End, true, true, tag.Id,
                "https://www.eveonline.com/news", "From the store snapshot."),
            (loaded.Id, loaded.Title, loaded.StartsAt, loaded.EndsAt!.Value, loaded.StartIsApproximate,
                loaded.EndIsApproximate, loaded.EventTagId!.Value, loaded.SourceUrl, loaded.Notes));
        Assert.Equal((TimeSpan.Zero, TimeSpan.Zero), (loaded.StartsAt.Offset, loaded.EndsAt.Value.Offset));

        var items = loaded.Items.OrderBy(i => i.Price.Currency).ToList();
        Assert.Equal(
            [
                (sale.Id, pack.Id, new Money(13.99m, Currency.EUR)),
                (sale.Id, pack.Id, new Money(14.978351234567m, Currency.USD)),
            ],
            items.Select(i => (i.SaleId, i.ProductId, i.Price)));
        Assert.Equal(
            [(ContentType.Plex, 50, null, null), (ContentType.Accelerator, 1, 12, 24)],
            items[0].BonusContents.Select(c => (c.ContentType, c.Quantity, c.AttributeBonus, c.DurationHours)));
        Assert.Empty(items[1].BonusContents);
    }

    [Fact]
    public void A_live_sale_is_loaded_without_an_end_or_a_tag()
    {
        Save(db => db.Add(new Sale("Flash sale", Start)));

        using var reader = CreateContext();
        var loaded = reader.Sales.Single();

        Assert.Null(loaded.EndsAt);
        Assert.Null(loaded.EventTagId);
        Assert.Null(loaded.SourceUrl);
        Assert.Equal("", loaded.Notes);
    }

    [Fact]
    public void A_products_own_contents_can_be_given_as_a_sales_bonus()
    {
        var pack = PlexPack();
        var sale = new Sale("Double PLEX", Start, End);
        sale.AddItem(pack, new Money(19.99m, Currency.USD), pack.Contents);
        Save(db =>
        {
            db.Add(pack);
            db.Add(sale);
        });

        using var reader = CreateContext();

        Assert.Equal(500, Assert.Single(reader.Products.Single().Contents).Quantity);
        Assert.Equal(500, Assert.Single(reader.Sales.Single().Items.Single().BonusContents).Quantity);
    }

    [Fact]
    public void A_saved_sale_still_rejects_a_second_price_for_a_product_in_one_currency()
    {
        var pack = PlexPack();
        var sale = new Sale("Black Friday 2025", Start, End);
        sale.AddItem(pack, new Money(14.99m, Currency.USD));
        Save(db =>
        {
            db.Add(pack);
            db.Add(sale);
        });

        using var db = CreateContext();
        var loaded = db.Sales.Single();

        Assert.Throws<DuplicateSaleItemException>(
            () => loaded.AddItem(db.Products.Single(), new Money(12.99m, Currency.USD)));
    }

    [Fact]
    public void An_item_can_be_added_to_a_saved_sale()
    {
        Save(db =>
        {
            db.Add(PlexPack());
            db.Add(new Sale("Black Friday 2025", Start, End));
        });
        using (var db = CreateContext())
        {
            db.Sales.Single().AddItem(db.Products.Single(), new Money(13.99m, Currency.EUR));
            db.SaveChanges();
        }

        using var reader = CreateContext();

        Assert.Equal(new Money(13.99m, Currency.EUR), reader.SaleItems.Single().Price);
    }

    [Theory]
    [InlineData("2025-11-01T00:00:00Z", "")]
    [InlineData("2025-11-24T10:59:59Z", "")]
    [InlineData("2025-11-24T11:00:00Z", "Black Friday")]
    [InlineData("2025-12-01T00:00:00Z", "Black Friday, Flash sale")]
    [InlineData("2025-12-02T12:00:00+02:00", "Black Friday, Flash sale")] // 10:00 UTC
    [InlineData("2025-12-02T11:00:00Z", "Flash sale")]
    [InlineData("2025-12-20T00:00:00Z", "Flash sale, Christmas")]
    [InlineData("2027-01-01T00:00:00Z", "Flash sale")]
    public void The_active_sales_at_a_moment_are_those_running_then(string at, string titles)
    {
        Save(db => db.AddRange(
            new Sale("Christmas", Utc(2025, 12, 18), Utc(2026, 1, 5)),
            new Sale("Summer", Utc(2025, 7, 1), Utc(2025, 7, 8)),
            new Sale("Black Friday", Start, End),
            new Sale("Flash sale", Utc(2025, 11, 30))));

        using var reader = CreateContext();
        var active = reader.Sales
            .Where(Sale.ActiveAt(DateTimeOffset.Parse(at, CultureInfo.InvariantCulture)))
            .OrderBy(s => s.StartsAt)
            .Select(s => s.Title);

        Assert.Equal(titles, string.Join(", ", active));
    }

    [Fact]
    public void A_new_database_has_the_recurring_occasions()
    {
        using var db = CreateContext();

        Assert.Equal(
            [
                ("Anniversary", 5),
                ("Black Friday", 11),
                ("Christmas", 12),
                ("Fanfest", null),
                ("Other", null),
                ("Summer", 7),
            ],
            db.EventTags.OrderBy(t => t.Name).AsEnumerable().Select(t => (t.Name, t.TypicalMonth)));
    }

    [Fact]
    public void A_sale_can_be_grouped_under_a_seeded_event_tag()
    {
        Save(db => db.Add(new Sale(
            "Black Friday 2025", Start, End, eventTagId: db.EventTags.Single(t => t.Name == "Black Friday").Id)));

        using var reader = CreateContext();
        var tagId = reader.Sales.Single().EventTagId;

        Assert.Equal("Black Friday", reader.EventTags.Single(t => t.Id == tagId).Name);
    }

    [Fact]
    public void Two_event_tags_cannot_have_the_same_name()
    {
        Assert.Throws<DbUpdateException>(() => Save(db => db.Add(new EventTag("Black Friday"))));
    }

    [Fact]
    public void A_product_that_has_been_in_a_sale_cannot_be_deleted()
    {
        var pack = PlexPack();
        var sale = new Sale("Black Friday 2025", Start, End);
        sale.AddItem(pack, new Money(14.99m, Currency.USD));
        Save(db =>
        {
            db.Add(pack);
            db.Add(sale);
        });

        Assert.Throws<DbUpdateException>(() => Save(db => db.Remove(db.Products.Single())));
    }

    [Theory]
    [InlineData("\"StartsAt\" timestamp with time zone NOT NULL")]
    [InlineData("ON \"Sales\" (\"StartsAt\", \"EndsAt\");")]
    [InlineData("ON \"SaleItems\" (\"ProductId\", \"Price_Currency\");")]
    [InlineData("CREATE UNIQUE INDEX \"IX_SaleItems_SaleId_ProductId_Price_Currency\" " +
        "ON \"SaleItems\" (\"SaleId\", \"ProductId\", \"Price_Currency\");")]
    [InlineData("INSERT INTO \"EventTags\"")]
    public void The_PostgreSQL_migrations_create_the_sales_schema(string sql)
    {
        // The migrations, not the model, hold the indexes on a price's currency. Their script needs no server.
        using var db = new AppDbContext(
            new DbContextOptionsBuilder<AppDbContext>().UseNpgsql("Host=unused").Options);

        var script = db.GetService<IMigrator>().GenerateScript();

        Assert.Contains(sql, script);
    }

    private static DateTimeOffset Utc(int year, int month, int day) => new(year, month, day, 0, 0, 0, TimeSpan.Zero);

    private static Product PlexPack(string slug = "plex-500") =>
        new(slug, "500 PLEX", Store.AccountStore, ProductKind.PlexPack, [ProductContent.Of(ContentType.Plex, 500)]);

    private void Save(Action<AppDbContext> change)
    {
        using var db = CreateContext();
        change(db);
        db.SaveChanges();
    }

    private AppDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options);
}
