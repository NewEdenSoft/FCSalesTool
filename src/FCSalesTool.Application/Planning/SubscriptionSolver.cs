using FCSalesTool.Application.Offers;
using FCSalesTool.Domain.Pricing;

namespace FCSalesTool.Application.Planning;

/// <summary>What has to be covered.</summary>
/// <param name="AccountCount">How many accounts, at least one.</param>
/// <param name="RequiredDays">Days of Omega each of them needs, the same for every account.</param>
public sealed record SubscriptionNeed(int AccountCount, int RequiredDays);

/// <summary>A number of one offer.</summary>
public sealed record Purchase(Offer Offer, int Quantity);

/// <summary>What is bought for one account, the longest Omega time first.</summary>
public sealed record AccountCoverage(IReadOnlyList<Purchase> Purchases)
{
    /// <summary>Days of Omega the purchases give.</summary>
    public int OmegaDays => Purchases.Sum(p => p.Offer.OmegaDays * p.Quantity);
}

/// <summary>What is bought, account by account.</summary>
public sealed record SubscriptionSolution(IReadOnlyList<AccountCoverage> Accounts);

/// <summary>
/// Finds the cheapest purchases that cover a need: an exact dynamic programme (ADR 0004) over the model in
/// docs/PLAN.md §5.3. Equally cheap solutions are ordered by fewest purchases, then by product slug, so the
/// same need and offers always give the same solution.
/// </summary>
/// <remarks>So far every offer is bound to the account it is bought for, and only its Omega time counts.</remarks>
public static class SubscriptionSolver
{
    /// <returns><c>null</c> when no combination of the offers covers the need.</returns>
    /// <exception cref="CurrencyMismatchException">The offers aren't all priced in one currency.</exception>
    public static SubscriptionSolution? Solve(SubscriptionNeed need, IReadOnlyList<Offer> offers)
    {
        // In slug order, which CoveragePattern relies on to break ties.
        var covering = offers
            .Where(o => o.OmegaDays > 0)
            .OrderBy(o => o.Product.Slug, StringComparer.Ordinal)
            .ToArray();
        RequireOneCurrency(covering);

        // The accounts share nothing but the prices, so what is best for one is best for each.
        if (BestPattern(covering, need.RequiredDays) is not { } best)
        {
            return null;
        }

        var coverage = new AccountCoverage(covering
            .Select((offer, index) => new Purchase(offer, best.Quantities[index]))
            .Where(p => p.Quantity > 0)
            .OrderByDescending(p => p.Offer.OmegaDays)
            .ThenBy(p => p.Offer.Product.Slug, StringComparer.Ordinal)
            .ToList());

        return new SubscriptionSolution(Enumerable.Repeat(coverage, need.AccountCount).ToList());
    }

    /// <summary>
    /// The best way to give one account at least <paramref name="requiredDays"/> days, or <c>null</c> when no
    /// offer gives any. Buying more of an offer is unlimited.
    /// </summary>
    private static CoveragePattern? BestPattern(Offer[] offers, int requiredDays)
    {
        var days = offers.Select(o => o.OmegaDays).ToArray();

        // best[d] covers at least d days. Taking any one offer out of it leaves the best for the days still
        // needed, because the order of patterns doesn't change when the same offer is added to both.
        var best = new CoveragePattern?[requiredDays + 1];
        best[0] = new CoveragePattern(0m, 0, new int[offers.Length]);
        for (var needed = 1; needed <= requiredDays; needed++)
        {
            for (var i = 0; i < offers.Length; i++)
            {
                if (best[Math.Max(0, needed - days[i])] is not { } rest)
                {
                    continue;
                }

                var candidate = rest.Plus(i, offers[i].Price.Amount);
                if (best[needed] is not { } current || candidate.CompareTo(current) < 0)
                {
                    best[needed] = candidate;
                }
            }
        }

        return best[requiredDays];
    }

    private static void RequireOneCurrency(Offer[] offers)
    {
        var other = Array.Find(offers, o => o.Price.Currency != offers[0].Price.Currency);
        if (other is not null)
        {
            throw new CurrencyMismatchException(offers[0].Price.Currency, other.Price.Currency);
        }
    }

    /// <summary>One account's mix of offers. Smaller is better.</summary>
    /// <param name="Quantities">How many of each offer, in slug order.</param>
    private sealed record CoveragePattern(decimal Cost, int PurchaseCount, int[] Quantities)
    {
        public CoveragePattern Plus(int offer, decimal price)
        {
            var quantities = (int[])Quantities.Clone();
            quantities[offer]++;
            return new CoveragePattern(Cost + price, PurchaseCount + 1, quantities);
        }

        /// <summary>The order of docs/PLAN.md §5.3: cost, then fewest purchases, then product slug.</summary>
        public int CompareTo(CoveragePattern other)
        {
            var order = Cost.CompareTo(other.Cost);
            if (order == 0)
            {
                order = PurchaseCount.CompareTo(other.PurchaseCount);
            }

            // By slug: the pattern with more of the first offer they differ on comes first.
            for (var i = 0; order == 0 && i < Quantities.Length; i++)
            {
                order = other.Quantities[i].CompareTo(Quantities[i]);
            }

            return order;
        }
    }
}
