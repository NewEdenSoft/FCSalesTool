using FCSalesTool.Application.Offers;
using FCSalesTool.Domain.Catalogue;
using FCSalesTool.Domain.Planning;
using FCSalesTool.Domain.Sales;

namespace FCSalesTool.Application.Planning;

/// <summary>The Subscription Planner: prices a need at each set of prices it is compared at.</summary>
public static class SubscriptionPlanner
{
    /// <param name="inputs">The need, and the currency to price it in.</param>
    /// <param name="products">The catalogue.</param>
    /// <param name="sales">The sales, at least those running at <paramref name="now"/>.</param>
    /// <param name="now">The moment the "now" row is priced at.</param>
    /// <returns><c>null</c> when today's offers can't cover the need.</returns>
    public static SubscriptionComparison? Compare(
        PlannerInputs inputs,
        IReadOnlyCollection<Product> products,
        IReadOnlyCollection<Sale> sales,
        DateTimeOffset now)
    {
        var today = Row(ComparisonRowKind.Now, "Now", PriceSet.Now(now, sales), inputs, products);
        return today is null ? null : new SubscriptionComparison([today]);
    }

    /// <returns><c>null</c> when the offers at these prices can't cover the need.</returns>
    private static ComparisonRow? Row(
        ComparisonRowKind kind,
        string label,
        PriceSet prices,
        PlannerInputs inputs,
        IReadOnlyCollection<Product> products)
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

        var accountMonths = inputs.AccountCount * inputs.Months;
        return new ComparisonRow(
            kind, label, total, total with { Amount = total.Amount / accountMonths }, accounts);
    }

    /// <summary>
    /// Omega bought for one account in the Account store. Bundles, the PLEX route and products with a purchase
    /// limit aren't planned with yet.
    /// </summary>
    private static bool IsDirectSubscription(Offer offer) =>
        offer.Product is { Kind: ProductKind.OmegaSub, PurchaseLimitPerAccount: null };
}
