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
        new(UtcDate(at), sales.Where(s => s.IsActiveAt(at)).ToList());

    /// <summary>The list prices at the moment <paramref name="at"/>, as if no sale were running.</summary>
    public static PriceSet ListPrices(DateTimeOffset at) => new(UtcDate(at), []);

    /// <summary>
    /// The prices as one <paramref name="sale"/> started: its sale item prices, and for every other product the
    /// list price of that UTC date. No other sale is in effect, even one that ran at the same time.
    /// </summary>
    public static PriceSet Of(Sale sale) => new(UtcDate(sale.StartsAt), [sale]);

    private static DateOnly UtcDate(DateTimeOffset at) => DateOnly.FromDateTime(at.UtcDateTime);
}
