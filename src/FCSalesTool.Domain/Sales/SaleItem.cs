using FCSalesTool.Domain.Catalogue;
using FCSalesTool.Domain.Pricing;

namespace FCSalesTool.Domain.Sales;

/// <summary>One product and its price within a <see cref="Sale"/>, plus any bonus contents added for that sale.</summary>
/// <remarks>Added with <see cref="Sale.AddItem"/>, which keeps a product to one price per currency.</remarks>
public sealed class SaleItem
{
    private readonly List<ProductContent> _bonusContents = [];

    // For EF Core, which fills the properties and collections itself.
    private SaleItem() => Price = null!;

    internal SaleItem(Guid saleId, Guid productId, Money price, IEnumerable<ProductContent> bonusContents)
    {
        SaleId = saleId;
        ProductId = productId;
        Price = price;

        // Copies, so no instance is shared with a product or another sale item.
        _bonusContents.AddRange(bonusContents.Select(c => c.Copy()));
    }

    public Guid Id { get; private set; } = Guid.NewGuid();

    public Guid SaleId { get; private set; }

    public Guid ProductId { get; private set; }

    /// <summary>What the product costs during the sale.</summary>
    public Money Price { get; private set; }

    /// <summary>What the sale adds on top of the product's own contents, such as extra PLEX; often nothing.</summary>
    public IReadOnlyList<ProductContent> BonusContents => _bonusContents;
}
