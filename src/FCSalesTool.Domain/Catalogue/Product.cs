using System.Text.RegularExpressions;
using FCSalesTool.Domain.Pricing;

namespace FCSalesTool.Domain.Catalogue;

/// <summary>Something sold in one <see cref="Catalogue.Store"/>, with fixed contents.</summary>
/// <remarks>
/// The same pack in both stores is two products, and a pack whose contents change is a new product.
/// </remarks>
public sealed partial class Product
{
    public const int SlugMaxLength = 100;
    public const int NameMaxLength = 128;

    private readonly List<ProductContent> _contents = [];
    private readonly List<ListPrice> _listPrices = [];

    // For EF Core, which fills the properties and collections itself.
    private Product()
    {
        Slug = null!;
        Name = null!;
    }

    public Product(
        string slug,
        string name,
        Store store,
        ProductKind kind,
        IEnumerable<ProductContent> contents,
        int? purchaseLimitPerAccount = null)
    {
        if (slug.Length > SlugMaxLength || !SlugPattern().IsMatch(slug))
        {
            throw new ArgumentException(
                $"A slug is lowercase letters and digits joined by single hyphens, at most {SlugMaxLength} characters.",
                nameof(slug));
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        name = name.Trim();
        if (name.Length > NameMaxLength)
        {
            throw new ArgumentException($"A name has at most {NameMaxLength} characters.", nameof(name));
        }

        if (purchaseLimitPerAccount is { } limit)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(limit, nameof(purchaseLimitPerAccount));
        }

        // Copies, so no two products share an instance.
        _contents.AddRange(contents.Select(c => c.Copy()));
        if (_contents.Count == 0)
        {
            throw new ArgumentException("A product contains at least one thing.", nameof(contents));
        }

        Slug = slug;
        Name = name;
        Store = store;
        Kind = kind;
        PurchaseLimitPerAccount = purchaseLimitPerAccount;
    }

    public Guid Id { get; private set; } = Guid.NewGuid();

    /// <summary>Unique, readable identifier, such as <c>omega-1-month</c>. Planners order ties by it.</summary>
    public string Slug { get; private set; }

    public string Name { get; private set; }

    public Store Store { get; private set; }

    public ProductKind Kind { get; private set; }

    /// <summary>Whether the product is still part of the catalogue CCP sells from.</summary>
    public bool IsActive { get; set; } = true;

    /// <summary>The most one account can buy, such as one for a starter pack; <c>null</c> when unlimited.</summary>
    public int? PurchaseLimitPerAccount { get; private set; }

    public IReadOnlyList<ProductContent> Contents => _contents;

    public IReadOnlyList<ListPrice> ListPrices => _listPrices;

    /// <summary>Records what the product regularly costs from one date to another, both included.</summary>
    /// <exception cref="ListPriceOverlapException">
    /// The product already has a list price in that currency on one of those days.
    /// </exception>
    public ListPrice AddListPrice(Money price, DateOnly validFrom, DateOnly? validTo = null)
    {
        RequireValidPrice(price);

        var listPrice = new ListPrice(Id, price, validFrom, validTo);
        var clash = _listPrices.FirstOrDefault(
            p => p.Price.Currency == price.Currency && p.Overlaps(listPrice));
        if (clash is not null)
        {
            throw new ListPriceOverlapException(Slug, price.Currency, clash);
        }

        _listPrices.Add(listPrice);
        return listPrice;
    }

    /// <summary>
    /// The list price in <paramref name="currency"/> on <paramref name="date"/>, or <c>null</c> when none is recorded.
    /// </summary>
    public ListPrice? ListPriceOn(Currency currency, DateOnly date) =>
        _listPrices.SingleOrDefault(p => p.Price.Currency == currency && p.Covers(date));

    /// <summary>The rules every price of this product follows, list price or not.</summary>
    internal void RequireValidPrice(Money price)
    {
        if (!Store.SellsIn(price.Currency))
        {
            throw new ArgumentException($"{Store} prices can't be in {price.Currency}.", nameof(price));
        }

        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(price.Amount, nameof(price));

        if (price.Currency == Currency.PLEX && !decimal.IsInteger(price.Amount))
        {
            throw new ArgumentException("A PLEX price is a whole number of PLEX.", nameof(price));
        }
    }

    // \z, not $: $ also matches before a trailing newline.
    [GeneratedRegex(@"^[a-z0-9]+(-[a-z0-9]+)*\z")]
    private static partial Regex SlugPattern();
}
