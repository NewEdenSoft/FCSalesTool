using FCSalesTool.Domain.Accounts;
using FCSalesTool.Domain.Catalogue;
using FCSalesTool.Domain.Planning;
using FCSalesTool.Domain.Pricing;
using FCSalesTool.Infrastructure.Identity;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace FCSalesTool.Infrastructure.Persistence;

// Not sealed: persistence tests derive from it to check how value types map on any entity.
public class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<AppUser, IdentityRole<Guid>, Guid>(options), IDataProtectionKeyContext
{
    private const int EnumNameMaxLength = 32;

    public DbSet<LinkedCharacter> LinkedCharacters => Set<LinkedCharacter>();

    public DbSet<UserSettings> UserSettings => Set<UserSettings>();

    /// <summary>The catalogue. A product loads with its contents and list prices.</summary>
    public DbSet<Product> Products => Set<Product>();

    public DbSet<ListPrice> ListPrices => Set<ListPrice>();

    public DbSet<StoreCheck> StoreChecks => Set<StoreCheck>();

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

            product.OwnsMany(p => p.Contents, content =>
            {
                content.ToTable("ProductContents");
                content.WithOwner().HasForeignKey("ProductId");

                // A key of its own: SQLite can't generate one that is part of a composite key.
                content.Property<int>("Id");
                content.HasKey("Id");
            });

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

            // SQLite, which the tests run on, can't order or aggregate a DateTimeOffset. Stored as the UTC
            // DateTime it can, and PostgreSQL uses the same column type either way.
            check.Property(c => c.CheckedAt)
                .HasConversion(at => at.UtcDateTime, utc => new DateTimeOffset(utc, TimeSpan.Zero));

            // A check stays on record when the account that made it is deleted.
            check.HasOne<AppUser>().WithMany().HasForeignKey(c => c.CheckedBy).OnDelete(DeleteBehavior.SetNull);
        });
    }
}
