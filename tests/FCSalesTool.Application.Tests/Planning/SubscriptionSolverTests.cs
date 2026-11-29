using FCSalesTool.Application.Offers;
using FCSalesTool.Application.Planning;
using FCSalesTool.Domain.Catalogue;
using FCSalesTool.Domain.Pricing;
using static FCSalesTool.Application.Tests.Planning.SolverOffers;

namespace FCSalesTool.Application.Tests.Planning;

/// <summary>Hand-written cases for the solver (ADR 0004).</summary>
public sealed class SubscriptionSolverTests
{
    /// <summary>Prices shaped like the Account store's: the longer the subscription, the cheaper the month.</summary>
    private static readonly Offer[] StorePrices =
    [
        Subscription("omega-1-month", 30, 19.99m),
        Subscription("omega-3-months", 90, 53.99m),
        Subscription("omega-6-months", 180, 95.99m),
        Subscription("omega-12-months", 360, 155.99m),
        Subscription("omega-24-months", 720, 263.99m),
    ];

    [Theory]
    // 18 months: 12 + 6 costs 251.98, less than 24 months.
    [InlineData(18, "omega-12-months,omega-6-months")]
    // 20 months: 24 months costs 263.99, less than 12 + 6 + 1 + 1 at 291.96.
    [InlineData(20, "omega-24-months")]
    // 5 months: 6 months costs 95.99, 3 + 1 + 1 costs 93.97.
    [InlineData(5, "omega-3-months,omega-1-month,omega-1-month")]
    // 36 months.
    [InlineData(36, "omega-24-months,omega-12-months")]
    public void Each_account_gets_the_cheapest_cover(int months, string expected)
    {
        var solution = SubscriptionSolver.Solve(new SubscriptionNeed(3, months * 30), StorePrices);

        Assert.NotNull(solution);
        Assert.Equal(3, solution.Accounts.Count);
        Assert.All(solution.Accounts, account => Assert.Equal(expected, Slugs(account)));
    }

    [Fact]
    public void Of_equal_costs_the_fewest_purchases_win_even_for_fractions_of_a_cent()
    {
        Offer[] offers = [Subscription("a-half", 30, 10.005m), Subscription("b-whole", 60, 20.01m)];

        var solution = SubscriptionSolver.Solve(new SubscriptionNeed(1, 60), offers);

        Assert.Equal("b-whole", Slugs(Assert.Single(solution!.Accounts)));
    }

    [Fact]
    public void Of_equal_costs_and_purchases_the_mix_holding_the_first_slug_wins()
    {
        // a + d and b + c both cost 5, give 5 days and are two purchases. Given out of order on purpose.
        Offer[] offers =
        [
            Subscription("c", 3, 3m),
            Subscription("d", 4, 4m),
            Subscription("b", 2, 2m),
            Subscription("a", 1, 1m),
        ];

        var solution = SubscriptionSolver.Solve(new SubscriptionNeed(1, 5), offers);

        Assert.Equal("d,a", Slugs(Assert.Single(solution!.Accounts)));
    }

    [Fact]
    public void Offers_without_Omega_time_cover_nothing()
    {
        var plex = new Product(
            "plex-500", "500 PLEX", Store.AccountStore, ProductKind.PlexPack,
            [ProductContent.Of(ContentType.Plex, 500)]);
        var offer = new Offer(plex, new Money(20m, Currency.USD), plex.Contents);

        Assert.Null(SubscriptionSolver.Solve(new SubscriptionNeed(1, 30), [offer]));
        Assert.Null(SubscriptionSolver.Solve(new SubscriptionNeed(1, 30), []));
    }

    [Fact]
    public void Offers_in_two_currencies_are_refused()
    {
        Offer[] offers = [Subscription("usd", 30, 20m), Subscription("eur", 30, 18m, Currency.EUR)];

        Assert.Throws<CurrencyMismatchException>(
            () => SubscriptionSolver.Solve(new SubscriptionNeed(1, 30), offers));
    }

    private static string Slugs(AccountCoverage account) => string.Join(
        ',', account.Purchases.SelectMany(p => Enumerable.Repeat(p.Offer.Product.Slug, p.Quantity)));
}
