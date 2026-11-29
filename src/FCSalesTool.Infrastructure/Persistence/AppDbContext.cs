using FCSalesTool.Domain.Accounts;
using FCSalesTool.Domain.Catalogue;
using FCSalesTool.Domain.Planning;
using FCSalesTool.Domain.Pricing;
using FCSalesTool.Domain.Sales;
using FCSalesTool.Infrastructure.Identity;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace FCSalesTool.Infrastructure.Persistence;

// Not sealed: persistence tests derive from it to check how value types map on any entity.
public class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<AppUser, IdentityRole<Guid>, Guid>(options), IDataProtectionKeyContext
{
    private const int EnumNameMaxLength = 32;

    // For date-times queries compare or order. SQLite, which the tests run on, can't do that with a
    // DateTimeOffset. Stored as the UTC DateTime it can, and PostgreSQL uses the same column type either way.
    private static readonly ValueConverter<DateTimeOffset, DateTime> AsUtcDateTime =
        new(at => at.UtcDateTime, utc => new DateTimeOffset(utc, TimeSpan.Zero));

    public DbSet<LinkedCharacter> LinkedCharacters => Set<LinkedCharacter>();

    public DbSet<UserSettings> UserSettings => Set<UserSettings>();

    /// <summary>The catalogue. A product loads with its contents and list prices.</summary>
    public DbSet<Product> Products => Set<Product>();

    public DbSet<ListPrice> ListPrices => Set<ListPrice>();

    public DbSet<StoreCheck> StoreChecks => Set<StoreCheck>();

    /// <summary>Every sale, past and present. A sale loads with its items and their bonus contents.</summary>
    public DbSet<Sale> Sales => Set<Sale>();

    public DbSet<SaleItem> SaleItems => Set<SaleItem>();

    public DbSet<EventTag> EventTags => Set<EventTag>();

    /// <summary>ASP.NET Core data protection keys (auth cookies, email tokens) survive restarts.</summary>
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        base.ConfigureConventions(configurationBuilder);

        // Every Money property, on any entity, becomes the columns <Property>_Amount and <Property>_Currency.
        // Amounts get no precision, so PostgreSQL stores them unrounded (numeric).
        configurationBuilder.ComplexProperties<Money>();

        // The code ("EUR", "PLEX"), not the enum number, so adding or reordering currencies can't change stored data.
        configurationBuilder.Properties<Currency>().HaveConversion<string>().HaveMaxLength(4);

        // Names, not numbers, for the same reason.
        configurationBuilder.Properties<Store>().HaveConversion<string>().HaveMaxLength(EnumNameMaxLength);
        configurationBuilder.Properties<ProductKind>().HaveConversion<string>().HaveMaxLength(EnumNameMaxLength);
        configurationBuilder.Properties<ContentType>().HaveConversion<string>().HaveMaxLength(EnumNameMaxLength);
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<AppUser>(user =>
        {
            user.Property(u => u.DisplayName).HasMaxLength(DisplayName.MaxLength).IsRequired();

            // Identity's EmailIndex is not unique; EVE-only accounts have no email, so
            // RequireUniqueEmail can't be used. Enforce uniqueness here (NULLs are distinct).
            user.HasIndex(u => u.NormalizedEmail).HasDatabaseName("EmailIndex").IsUnique();

            user.HasMany(u => u.Characters)
                .WithOne(c => c.User)
                .HasForeignKey(c => c.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // At most one row per user, removed with the account.
        builder.Entity<UserSettings>(settings =>
        {
            settings.HasKey(s => s.UserId);
            settings.HasOne<AppUser>().WithOne().HasForeignKey<UserSettings>(s => s.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<LinkedCharacter>(character =>
        {
            character.HasKey(c => c.CharacterId);
            character.Property(c => c.CharacterId).ValueGeneratedNever();
            character.Property(c => c.Name).HasMaxLength(64).IsRequired();
            character.Property(c => c.OwnerHash).HasMaxLength(128);
            character.HasIndex(c => c.UserId);
        });

        builder.Entity<Product>(product =>
        {
            product.Property(p => p.Id).ValueGeneratedNever();
            product.Property(p => p.Slug).HasMaxLength(Product.SlugMaxLength);
            product.Property(p => p.Name).HasMaxLength(Product.NameMaxLength);
            product.HasIndex(p => p.Slug).IsUnique();

            product.OwnsMany(p => p.Contents, content => MapContents(content, "ProductContents", "ProductId"));

            product.HasMany(p => p.ListPrices).WithOne().HasForeignKey(l => l.ProductId);

            // Always loaded, so AddListPrice sees every price it must not overlap.
            product.Navigation(p => p.ListPrices).AutoInclude();
        });

        // EF Core can't index a column of a complex type such as Money, so the AddProductCatalogue
        // migration creates the index on (ProductId, Price_Currency, ValidFrom) itself.
        builder.Entity<ListPrice>().Property(l => l.Id).ValueGeneratedNever();

        builder.Entity<StoreCheck>(check =>
        {
            check.Property(c => c.Id).ValueGeneratedNever();
            check.HasIndex(c => new { c.Store, c.CheckedAt });
            check.Property(c => c.CheckedAt).HasConversion(AsUtcDateTime);

            // A check stays on record when the account that made it is deleted.
            check.HasOne<AppUser>().WithMany().HasForeignKey(c => c.CheckedBy).OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<EventTag>(tag =>
        {
            tag.Property(t => t.Id).ValueGeneratedNever();
            tag.Property(t => t.Name).HasMaxLength(EventTag.NameMaxLength);
            tag.HasIndex(t => t.Name).IsUnique();

            // The occasions every database starts with. The ids are fixed, so migrations don't replace the rows.
            tag.HasData(
                Seeded("46a0f0bb-0d0f-4a53-9c39-5d1f3f6f8a01", "Black Friday", 11),
                Seeded("46a0f0bb-0d0f-4a53-9c39-5d1f3f6f8a02", "Christmas", 12),
                Seeded("46a0f0bb-0d0f-4a53-9c39-5d1f3f6f8a03", "Anniversary", 5),
                Seeded("46a0f0bb-0d0f-4a53-9c39-5d1f3f6f8a04", "Summer", 7),
                Seeded("46a0f0bb-0d0f-4a53-9c39-5d1f3f6f8a05", "Fanfest", null),
                Seeded("46a0f0bb-0d0f-4a53-9c39-5d1f3f6f8a06", "Other", null));

            static object Seeded(string id, string name, int? typicalMonth) =>
                new { Id = Guid.Parse(id), Name = name, TypicalMonth = typicalMonth };
        });

        builder.Entity<Sale>(sale =>
        {
            sale.Property(s => s.Id).ValueGeneratedNever();
            sale.Property(s => s.Title).HasMaxLength(Sale.TitleMaxLength);
            sale.Property(s => s.SourceUrl).HasMaxLength(Sale.SourceUrlMaxLength);
            sale.Property(s => s.StartsAt).HasConversion(AsUtcDateTime);
            sale.Property(s => s.EndsAt).HasConversion(AsUtcDateTime);
            sale.HasIndex(s => new { s.StartsAt, s.EndsAt });
            sale.HasOne<EventTag>().WithMany().HasForeignKey(s => s.EventTagId);
            sale.HasMany(s => s.Items).WithOne().HasForeignKey(i => i.SaleId);

            // Always loaded, so AddItem sees every item it must not repeat.
            sale.Navigation(s => s.Items).AutoInclude();
        });

        // EF Core can't index a column of a complex type such as Money, so the AddSales migration creates
        // the indexes on (ProductId, Price_Currency) and, unique, on (SaleId, ProductId, Price_Currency) itself.
        builder.Entity<SaleItem>(item =>
        {
            item.Property(i => i.Id).ValueGeneratedNever();

            // Sales are history, so a product that has been in one can't be deleted.
            item.HasOne<Product>().WithMany().HasForeignKey(i => i.ProductId).OnDelete(DeleteBehavior.Restrict);

            item.OwnsMany(i => i.BonusContents, content => MapContents(content, "SaleItemBonusContents", "SaleItemId"));
        });
    }

    private static void MapContents<TOwner>(
        OwnedNavigationBuilder<TOwner, ProductContent> content, string table, string ownerKey)
        where TOwner : class
    {
        content.ToTable(table);
        content.WithOwner().HasForeignKey(ownerKey);

        // A key of its own: SQLite can't generate one that is part of a composite key.
        content.Property<int>("Id");
        content.HasKey("Id");
    }
}
