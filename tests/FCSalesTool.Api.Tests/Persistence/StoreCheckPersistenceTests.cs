using FCSalesTool.Domain.Catalogue;
using FCSalesTool.Infrastructure.Identity;
using FCSalesTool.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace FCSalesTool.Api.Tests.Persistence;

public sealed class StoreCheckPersistenceTests : IDisposable
{
    private static readonly DateTimeOffset Noon = new(2026, 11, 28, 12, 0, 0, TimeSpan.Zero);

    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    public StoreCheckPersistenceTests()
    {
        _connection.Open();
        using var db = CreateContext();
        db.Database.EnsureCreated();
    }

    public void Dispose() => _connection.Dispose();

    [Fact]
    public void A_store_check_is_saved_and_loaded_with_the_admin_who_made_it()
    {
        var admin = SaveUser();
        var check = new StoreCheck(Store.NewEdenStore, Noon, checkedBy: admin.Id);
        Save(check);

        using var reader = CreateContext();
        var loaded = reader.StoreChecks.Single();

        Assert.Equal(
            (check.Id, Store.NewEdenStore, Noon, admin.Id),
            (loaded.Id, loaded.Store, loaded.CheckedAt, loaded.CheckedBy));
    }

    [Fact]
    public async Task The_latest_check_of_each_store_is_the_most_recent_one()
    {
        // Saved out of order, so the answer can't come from which row is first or last.
        Save(
            new StoreCheck(Store.AccountStore, Noon.AddDays(-7)),
            new StoreCheck(Store.AccountStore, Noon),
            new StoreCheck(Store.AccountStore, Noon.AddDays(-30)),
            new StoreCheck(Store.NewEdenStore, Noon.AddMinutes(-1)),
            new StoreCheck(Store.NewEdenStore, Noon.AddDays(-2)));
        using var db = CreateContext();

        var latest = await db.StoreChecks.LatestPerStoreAsync(TestContext.Current.CancellationToken);

        Assert.Equal(Noon, latest[Store.AccountStore]);
        Assert.Equal(Noon.AddMinutes(-1), latest[Store.NewEdenStore]);
    }

    [Fact]
    public async Task A_store_that_was_never_checked_has_no_latest_check()
    {
        Save(new StoreCheck(Store.AccountStore, Noon));
        using var db = CreateContext();

        var latest = await db.StoreChecks.LatestPerStoreAsync(TestContext.Current.CancellationToken);

        Assert.Equal(Noon, latest[Store.AccountStore]);
        Assert.Null(latest[Store.NewEdenStore]);
    }

    [Fact]
    public void Deleting_an_account_keeps_its_store_checks_without_saying_who_made_them()
    {
        var admin = SaveUser();
        Save(new StoreCheck(Store.AccountStore, Noon, checkedBy: admin.Id));
        using (var db = CreateContext())
        {
            db.Users.Remove(db.Users.Single());
            db.SaveChanges();
        }

        using var reader = CreateContext();
        var check = reader.StoreChecks.Single();

        Assert.Equal((Noon, (Guid?)null), (check.CheckedAt, check.CheckedBy));
    }

    [Fact]
    public void PostgreSQL_indexes_store_checks_by_store_and_time()
    {
        // A real database is built by the migrations. Generating their script needs no server.
        using var db = new AppDbContext(
            new DbContextOptionsBuilder<AppDbContext>().UseNpgsql("Host=unused").Options);

        var script = db.GetService<IMigrator>().GenerateScript();

        Assert.Contains("\"CheckedAt\" timestamp with time zone NOT NULL", script);
        Assert.Contains("ON \"StoreChecks\" (\"Store\", \"CheckedAt\");", script);
    }

    private AppUser SaveUser()
    {
        var user = new AppUser { Id = Guid.CreateVersion7(), DisplayName = "Admin", CreatedAt = Noon };
        using var db = CreateContext();
        db.Users.Add(user);
        db.SaveChanges();
        return user;
    }

    private void Save(params StoreCheck[] checks)
    {
        using var db = CreateContext();
        db.StoreChecks.AddRange(checks);
        db.SaveChanges();
    }

    private AppDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options);
}
