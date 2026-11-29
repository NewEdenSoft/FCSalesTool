using FCSalesTool.Domain.Sales;

namespace FCSalesTool.Application.Offers;

/// <summary>
/// Which prices offers are derived at: the list prices of one day, replaced by the sale item prices of the
/// sales in effect.
/// </summary>
public sealed class PriceSet
{
    private PriceSet(DateOnly listPriceDate, IReadOnlyList<Sale> sales)
    {
        ListPriceDate = listPriceDate;
        Sales = sales;
    }

    /// <summary>The day whose list prices apply to a product none of <see cref="Sales"/> covers.</summary>
    public DateOnly ListPriceDate { get; }

    /// <summary>The sales whose prices apply.</summary>
    public IReadOnlyList<Sale> Sales { get; }

    /// <summary>
    /// The prices at the moment <paramref name="at"/>: every one of <paramref name="sales"/> that is running then
    /// is in effect, and list prices go by the UTC date.
    /// </summary>
    public static PriceSet Now(DateTimeOffset at, IEnumerable<Sale> sales) =>
        new(DateOnly.FromDateTime(at.UtcDateTime), sales.Where(s => s.IsActiveAt(at)).ToList());
}
