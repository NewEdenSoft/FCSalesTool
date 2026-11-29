using FCSalesTool.Domain.Pricing;

namespace FCSalesTool.Domain.Catalogue;

/// <summary>What a <see cref="Product"/> regularly costs over a range of dates, outside any sale.</summary>
/// <remarks>Added with <see cref="Product.AddListPrice"/>, which keeps the ranges from overlapping.</remarks>
public sealed class ListPrice
{
    // For EF Core, which fills the properties itself.
    private ListPrice() => Price = null!;

    internal ListPrice(Guid productId, Money price, DateOnly validFrom, DateOnly? validTo)
    {
        if (validTo < validFrom)
        {
            throw new ArgumentException("A price can't end before it starts.", nameof(validTo));
        }

        ProductId = productId;
        Price = price;
        ValidFrom = validFrom;
        ValidTo = validTo;
    }

    public Guid Id { get; private set; } = Guid.NewGuid();

    public Guid ProductId { get; private set; }

    public Money Price { get; private set; }

    /// <summary>The first day the price applies.</summary>
    public DateOnly ValidFrom { get; private set; }

    /// <summary>The last day the price applies; <c>null</c> while no end is known.</summary>
    public DateOnly? ValidTo { get; private set; }

    public bool Covers(DateOnly date) => ValidFrom <= date && (ValidTo is null || date <= ValidTo);

    /// <summary>Whether the two date ranges share at least one day.</summary>
    internal bool Overlaps(ListPrice other) =>
        (other.ValidTo is null || ValidFrom <= other.ValidTo) && (ValidTo is null || other.ValidFrom <= ValidTo);
}
