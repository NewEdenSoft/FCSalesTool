using FCSalesTool.Application.Offers;
using FCSalesTool.Application.Planning;
using static FCSalesTool.Application.Tests.Planning.SolverOffers;

namespace FCSalesTool.Application.Tests.Planning;

/// <summary>
/// The solver against a brute-force solver on tiny randomised cases (ADR 0004). The brute force tries every
/// purchase for every account and ranks whole solutions by docs/PLAN.md §5.3, sharing no code with the solver.
/// </summary>
public sealed class SubscriptionSolverBruteForceTests
{
    private const int Cases = 400;

    [Fact]
    public void The_solver_finds_the_same_best_solution_as_trying_every_combination()
    {
        for (var seed = 0; seed < Cases; seed++)
        {
            var random = new Random(seed);
            var need = new SubscriptionNeed(random.Next(1, 3), random.Next(1, 7));
            // Few distinct prices, so ties are common. Slugs in random order, so input order can't decide them.
            var offers = new[] { "a", "b", "c" }
                .OrderBy(_ => random.Next())
                .Take(random.Next(1, 4))
                .Select(slug => Subscription(slug, random.Next(1, 5), random.Next(1, 5)))
                .ToList();
            var description = $"seed {seed}: {need}, " + string.Join(
                "; ", offers.Select(o => $"{o.Product.Slug} {o.OmegaDays}d {o.Price.Amount}"));

            var solution = SubscriptionSolver.Solve(need, offers);

            Assert.True(solution is not null, description);
            Assert.True(solution.Accounts.Count == need.AccountCount, description);
            Assert.True(solution.Accounts.All(a => a.OmegaDays >= need.RequiredDays), description);
            var found = Rank.Of(solution.Accounts.SelectMany(a => a.Purchases));
            var best = BruteForce(need, offers);
            Assert.True(found.CompareTo(best) == 0, $"{description}: found {found}, best is {best}");
        }
    }

    private static Rank BruteForce(SubscriptionNeed need, IReadOnlyList<Offer> offers)
    {
        var covers = AccountCovers(need.RequiredDays, offers).ToList();

        IEnumerable<IEnumerable<Purchase>> solutions = [[]];
        for (var account = 0; account < need.AccountCount; account++)
        {
            solutions = solutions.SelectMany(soFar => covers, (soFar, cover) => soFar.Concat(cover));
        }

        return solutions.Select(Rank.Of).Min()!;
    }

    /// <summary>Every way to cover one account, without ever buying more of an offer than covers it alone.</summary>
    private static IEnumerable<List<Purchase>> AccountCovers(int requiredDays, IReadOnlyList<Offer> offers)
    {
        IEnumerable<List<Purchase>> mixes = [[]];
        foreach (var offer in offers)
        {
            var most = (requiredDays + offer.OmegaDays - 1) / offer.OmegaDays;
            mixes = mixes
                .SelectMany(
                    mix => Enumerable.Range(0, most + 1),
                    (mix, quantity) => new List<Purchase>(mix) { new(offer, quantity) })
                .ToList();
        }

        return mixes.Where(mix => mix.Sum(p => p.Offer.OmegaDays * p.Quantity) >= requiredDays);
    }

    /// <summary>Cost, then number of purchases, then the bought slugs in order, compared one by one.</summary>
    private sealed record Rank(decimal Cost, int Purchases, string Slugs) : IComparable<Rank>
    {
        public static Rank Of(IEnumerable<Purchase> purchases)
        {
            var units = purchases
                .SelectMany(p => Enumerable.Repeat(p.Offer, p.Quantity))
                .OrderBy(o => o.Product.Slug, StringComparer.Ordinal)
                .ToList();
            // Slugs are single letters here, so comparing the strings compares the lists.
            return new Rank(
                units.Sum(o => o.Price.Amount), units.Count, string.Concat(units.Select(o => o.Product.Slug)));
        }

        public int CompareTo(Rank? other) =>
            (Cost, Purchases).CompareTo((other!.Cost, other.Purchases)) is var order && order != 0
                ? order
                : string.CompareOrdinal(Slugs, other.Slugs);
    }
}
