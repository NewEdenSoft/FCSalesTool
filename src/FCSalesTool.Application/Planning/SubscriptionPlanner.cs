using FCSalesTool.Application.Offers;
using FCSalesTool.Domain.Catalogue;
using FCSalesTool.Domain.Planning;
using FCSalesTool.Domain.Pricing;
using FCSalesTool.Domain.Sales;

namespace FCSalesTool.Application.Planning;

/// <summary>The Subscription Planner: prices a need at each set of prices it is compared at.</summary>
public static class SubscriptionPlanner
{
    /// <param name="inputs">The need, and the currency to price it in.</param>
    /// <param name="products">The catalogue.</param>
    /// <param name="sales">
    /// The sales, at least those running at <paramref name="now"/> and those started since
    /// <see cref="LookbackStart"/>.
    /// </param>
    /// <param name="eventTags">The event tags the sales are grouped by.</param>
    /// <param name="now">The moment the "now" row is priced at.</param>
    /// <param name="lookbackMonths">How far back a sale may have started to get a row of its own.</param>
    /// <returns><c>null</c> when today's offers can't cover the need.</returns>
    public static SubscriptionComparison? Compare(
        PlannerInputs inputs,
        IReadOnlyCollection<Product> products,
        IReadOnlyCollection<Sale> sales,
        IReadOnlyCollection<EventTag> eventTags,
        DateTimeOffset now,
        int lookbackMonths)
    {
        if (CheapestPlan(PriceSet.Now(now, sales), inputs, products) is not { } today)
        {
            return null;
        }

        var listPrices = CheapestPlan(PriceSet.ListPrices(now), inputs, products);
        return new SubscriptionComparison(
        [
            Row(ComparisonRowKind.Now, "Now", today),
            Row(ComparisonRowKind.List, "List prices", listPrices),
            .. LastSales(sales, eventTags, LookbackStart(now, lookbackMonths), now).Select(last => Row(
                ComparisonRowKind.Sale,
                last.Tag.Name,
                CheapestPlan(PriceSet.Of(last.Sale), inputs, products),
                last.Sale)),
        ]);

        ComparisonRow Row(ComparisonRowKind kind, string label, Plan? plan, Sale? sale = null)
        {
            var accountMonths = inputs.AccountCount * inputs.Months;
            var cost = plan is null
                ? null
                : new RowCost(
                    plan.Total,
                    plan.Total with { Amount = plan.Total.Amount / accountMonths },
                    plan.Total - today.Total,
                    plan.Accounts);
            return new ComparisonRow(kind, label, sale, cost);
        }
    }

    /// <summary>The earliest start of a sale that can still have a row.</summary>
    public static DateTimeOffset LookbackStart(DateTimeOffset now, int lookbackMonths) =>
        now.AddMonths(-lookbackMonths);

    /// <summary>
    /// The most recent sale of every event tag that has had one start from <paramref name="since"/> until
    /// <paramref name="now"/>, the latest first. Of sales that started together, the one ending last counts, then
    /// the first by title.
    /// </summary>
    private static IEnumerable<(EventTag Tag, Sale Sale)> LastSales(
        IEnumerable<Sale> sales, IEnumerable<EventTag> eventTags, DateTimeOffset since, DateTimeOffset now) =>
        eventTags
            .Join(
                sales.Where(sale => since <= sale.StartsAt && sale.StartsAt <= now),
                tag => tag.Id,
                sale => sale.EventTagId,
                (tag, sale) => (Tag: tag, Sale: sale))
            .GroupBy(s => s.Tag.Id)
            .Select(tagged => tagged
                .OrderByDescending(s => s.Sale.StartsAt)
                .ThenByDescending(s => s.Sale.EndsAt ?? DateTimeOffset.MaxValue)
                .ThenBy(s => s.Sale.Title, StringComparer.Ordinal)
                .ThenBy(s => s.Sale.Id)
                .First())
            .OrderByDescending(s => s.Sale.StartsAt)
            .ThenBy(s => s.Tag.Name, StringComparer.Ordinal);

    /// <summary>The cheapest purchases that cover the need at one set of prices.</summary>
    /// <returns><c>null</c> when the offers at these prices can't cover the need.</returns>
    private static Plan? CheapestPlan(PriceSet prices, PlannerInputs inputs, IReadOnlyCollection<Product> products)
    {
        var offers = OfferService.OffersFor(products, prices, inputs.Currency)
            .Where(IsDirectSubscription)
            .ToList();
        var need = new SubscriptionNeed(inputs.AccountCount, inputs.RequiredDays);
        if (SubscriptionSolver.Solve(need, offers) is not { } solution)
        {
            return null;
        }

        var accounts = solution.Accounts
            .Select((account, index) =>
                new AccountPlan(index + 1, account.Purchases, account.OmegaDays - inputs.RequiredDays))
            .ToList();
        var total = accounts
            .SelectMany(a => a.Purchases)
            .Select(p => p.Offer.Price * p.Quantity)
            .Aggregate((sum, price) => sum + price);

        return new Plan(total, accounts);
    }

    /// <summary>
    /// Omega bought for one account in the Account store. Bundles, the PLEX route and products with a purchase
    /// limit aren't planned with yet.
    /// </summary>
    private static bool IsDirectSubscription(Offer offer) =>
        offer.Product is { Kind: ProductKind.OmegaSub, PurchaseLimitPerAccount: null };

    /// <summary>What to buy for each account, and what it all costs.</summary>
    private sealed record Plan(Money Total, IReadOnlyList<AccountPlan> Accounts);
}
