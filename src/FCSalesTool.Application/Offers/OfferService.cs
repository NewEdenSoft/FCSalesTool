using FCSalesTool.Domain.Catalogue;
using FCSalesTool.Domain.Pricing;
using FCSalesTool.Domain.Sales;

namespace FCSalesTool.Application.Offers;

/// <summary>Derives offers from the catalogue and its sales (ADR 0001).</summary>
public static class OfferService
{
    /// <summary>The offers in <paramref name="currency"/> at one set of prices, ordered by product slug.</summary>
    /// <remarks>
    /// A product costs its sale item price when a sale of the set covers it, otherwise its list price. A product
    /// with neither in that currency has no offer, and nor has one that is no longer in the catalogue.
    /// </remarks>
    public static IReadOnlyList<Offer> OffersFor(IEnumerable<Product> products, PriceSet prices, Currency currency)
    {
        var saleItems = BestSaleItems(prices.Sales, currency);

        return products
            .Where(product => product.IsActive)
            .OrderBy(product => product.Slug, StringComparer.Ordinal)
            .Select(product => saleItems.TryGetValue(product.Id, out var item)
                ? new Offer(product, item.Price, [.. product.Contents, .. item.BonusContents])
                : product.ListPriceOn(currency, prices.ListPriceDate) is { } listPrice
                    ? new Offer(product, listPrice.Price, product.Contents)
                    : null)
            .OfType<Offer>()
            .ToList();
    }

    /// <summary>
    /// The sale item that counts for each product: the cheapest, and of equally cheap ones the item of the sale
    /// that started last.
    /// </summary>
    private static Dictionary<Guid, SaleItem> BestSaleItems(IEnumerable<Sale> sales, Currency currency) =>
        sales
            .SelectMany(sale => sale.Items, (sale, item) => (sale, item))
            .Where(s => s.item.Price.Currency == currency)
            .GroupBy(s => s.item.ProductId)
            .ToDictionary(
                product => product.Key,
                product => product
                    .OrderBy(s => s.item.Price.Amount)
                    .ThenByDescending(s => s.sale.StartsAt)
                    .ThenBy(s => s.item.Id)
                    .First()
                    .item);
}
