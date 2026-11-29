using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using FCSalesTool.Domain.Catalogue;
using FCSalesTool.Domain.Pricing;
using FCSalesTool.Domain.Sales;
using FCSalesTool.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace FCSalesTool.Api.Tests;

/// <summary><c>POST /api/planner/subscription</c>. Each test has a database of its own.</summary>
public sealed partial class PlannerEndpointTests : IDisposable
{
    private const string Path = "/api/planner/subscription";

    private static readonly DateOnly LongAgo = new(2020, 1, 1);

    private readonly ApiFactory _factory = new();

    public PlannerEndpointTests() =>
        _factory.Clock.FixedNow = new DateTimeOffset(2026, 6, 15, 12, 0, 0, TimeSpan.Zero);

    private static CancellationToken Ct => TestApi.Ct;

    public void Dispose() => _factory.Dispose();

    [Fact]
    public async Task One_account_for_one_month_costs_the_list_price_of_a_one_month_subscription()
    {
        await Seed(Subscription("omega-1-month", "Omega 1 month", days: 30, usd: 20m));

        var plan = await Plan(accountCount: 1, months: 1);

        var row = plan.Now;
        Assert.Equal(("now", "Now"), (row.Kind, row.Label));
        Assert.Equal(Usd(20m), row.Total);
        Assert.Equal(Usd(20m), row.CostPerAccountMonth);
        var account = Assert.Single(row.Accounts);
        Assert.Equal((1, 0), (account.AccountNumber, account.ExtraDays));
        Assert.Equal(
            new PurchaseJson(new ProductJson("omega-1-month", "Omega 1 month"), "AccountStore", 1, Usd(20m)),
            Assert.Single(account.Purchases));
    }

    [Fact]
    public async Task Every_account_gets_the_cheapest_combination_of_subscriptions()
    {
        await Seed(
            Subscription("omega-1-month", "Omega 1 month", days: 30, usd: 20m),
            Subscription("omega-3-months", "Omega 3 months", days: 90, usd: 50m),
            Subscription("omega-12-months", "Omega 12 months", days: 360, usd: 180m));

        var plan = await Plan(accountCount: 2, months: 4);

        var row = plan.Now;
        Assert.Equal(Usd(140m), row.Total);
        Assert.Equal(Usd(17.5m), row.CostPerAccountMonth);
        Assert.Equal([1, 2], row.Accounts.Select(a => a.AccountNumber));
        Assert.All(row.Accounts, account =>
        {
            // The longest subscription first.
            Assert.Equal(
                [("omega-3-months", 1, Usd(50m)), ("omega-1-month", 1, Usd(20m))],
                account.Purchases.Select(p => (p.Product.Slug, p.Quantity, p.Price)));
            Assert.Equal(0, account.ExtraDays);
        });
    }

    [Fact]
    public async Task A_longer_subscription_that_costs_less_than_an_exact_fit_is_bought_and_its_extra_days_shown()
    {
        await Seed(
            Subscription("omega-1-month", "Omega 1 month", days: 30, usd: 20m),
            Subscription("omega-12-months", "Omega 12 months", days: 360, usd: 150m));

        var plan = await Plan(accountCount: 1, months: 10);

        var row = plan.Now;
        Assert.Equal(Usd(150m), row.Total);
        // Cost per account-month is over the months needed, not the days bought.
        Assert.Equal(Usd(15m), row.CostPerAccountMonth);
        var account = Assert.Single(row.Accounts);
        Assert.Equal(60, account.ExtraDays);
        Assert.Equal("omega-12-months", Assert.Single(account.Purchases).Product.Slug);
    }

    [Fact]
    public async Task A_product_in_a_running_sale_costs_its_sale_price()
    {
        var month = Subscription("omega-1-month", "Omega 1 month", days: 30, usd: 20m);
        var year = Subscription("omega-12-months", "Omega 12 months", days: 360, usd: 180m);
        await Seed(month, year, SaleOf(Yesterday, Tomorrow, (year, Dollars(120m))));

        var plan = await Plan(accountCount: 1, months: 12);

        var row = plan.Now;
        Assert.Equal(Usd(120m), row.Total);
        var purchase = Assert.Single(Assert.Single(row.Accounts).Purchases);
        Assert.Equal(("omega-12-months", Usd(120m)), (purchase.Product.Slug, purchase.Price));
    }

    [Fact]
    public async Task A_sale_price_applies_even_when_it_is_higher_than_the_list_price()
    {
        var month = Subscription("omega-1-month", "Omega 1 month", days: 30, usd: 20m);
        await Seed(month, SaleOf(Yesterday, Tomorrow, (month, Dollars(25m))));

        var plan = await Plan(accountCount: 1, months: 1);

        Assert.Equal(Usd(25m), plan.Now.Total);
    }

    [Theory]
    // Not started yet.
    [InlineData("2026-06-15T12:00:01Z", "2026-06-20T00:00:00Z", 20)]
    // Over: the end is the first moment the sale no longer runs.
    [InlineData("2026-06-01T00:00:00Z", "2026-06-15T12:00:00Z", 20)]
    // Starting this moment.
    [InlineData("2026-06-15T12:00:00Z", "2026-06-20T00:00:00Z", 5)]
    // Live with no known end.
    [InlineData("2026-06-01T00:00:00Z", null, 5)]
    public async Task A_sale_price_applies_only_while_the_sale_runs(string startsAt, string? endsAt, int expected)
    {
        var month = Subscription("omega-1-month", "Omega 1 month", days: 30, usd: 20m);
        await Seed(month, SaleOf(Utc(startsAt), endsAt is null ? null : Utc(endsAt), (month, Dollars(5m))));

        var plan = await Plan(accountCount: 1, months: 1);

        Assert.Equal(Usd(expected), plan.Now.Total);
    }

    [Fact]
    public async Task When_running_sales_overlap_the_lowest_price_wins()
    {
        var month = Subscription("omega-1-month", "Omega 1 month", days: 30, usd: 20m);
        await Seed(
            month,
            SaleOf(Yesterday.AddDays(-5), Tomorrow, (month, Dollars(17m))),
            SaleOf(Yesterday, Tomorrow, (month, Dollars(12m))),
            SaleOf(Yesterday.AddDays(-1), null, (month, Dollars(15m))));

        var plan = await Plan(accountCount: 1, months: 1);

        Assert.Equal(Usd(12m), plan.Now.Total);
    }

    [Fact]
    public async Task A_product_sold_only_during_a_sale_can_be_bought_while_the_sale_runs()
    {
        var month = Subscription("omega-1-month", "Omega 1 month", days: 30, usd: 20m);
        var saleOnly = Subscription("omega-2-months", "Omega 2 months", days: 60);
        await Seed(month, saleOnly, SaleOf(Yesterday, Tomorrow, (saleOnly, Dollars(30m))));

        var plan = await Plan(accountCount: 1, months: 2);

        var purchase = Assert.Single(Assert.Single(plan.Now.Accounts).Purchases);
        Assert.Equal(("omega-2-months", Usd(30m)), (purchase.Product.Slug, purchase.Price));
    }

    [Fact]
    public async Task Omega_days_a_sale_adds_to_a_subscription_count_towards_the_need()
    {
        var month = Subscription("omega-1-month", "Omega 1 month", days: 30, usd: 20m);
        var sale = new Sale("Extra week", Yesterday, Tomorrow);
        sale.AddItem(month, Dollars(20m), [ProductContent.Of(ContentType.OmegaDays, 30)]);
        await Seed(month, sale);

        var plan = await Plan(accountCount: 1, months: 2);

        var row = plan.Now;
        Assert.Equal(Usd(20m), row.Total);
        Assert.Equal(1, Assert.Single(Assert.Single(row.Accounts).Purchases).Quantity);
    }

    [Theory]
    // The last day the old price applies, and the first day of the new one. Dates are UTC.
    [InlineData("2026-03-31T23:59:59Z", 20)]
    [InlineData("2026-04-01T00:00:00Z", 22)]
    [InlineData("2026-04-01T01:30:00+02:00", 20)]
    public async Task The_list_price_of_the_day_is_used(string now, int expected)
    {
        var month = Subscription("omega-1-month", "Omega 1 month", days: 30);
        month.AddListPrice(Dollars(20m), LongAgo, new DateOnly(2026, 3, 31));
        month.AddListPrice(Dollars(22m), new DateOnly(2026, 4, 1));
        await Seed(month);
        _factory.Clock.FixedNow = Utc(now);

        var plan = await Plan(accountCount: 1, months: 1);

        Assert.Equal(Usd(expected), plan.Now.Total);
    }

    [Fact]
    public async Task A_product_with_no_price_today_is_not_part_of_the_plan()
    {
        var month = Subscription("omega-1-month", "Omega 1 month", days: 30, usd: 20m);
        var retired = Subscription("omega-3-months", "Omega 3 months", days: 90);
        retired.AddListPrice(Dollars(1m), LongAgo, new DateOnly(2025, 12, 31));
        var upcoming = Subscription("omega-6-months", "Omega 6 months", days: 180);
        upcoming.AddListPrice(Dollars(1m), new DateOnly(2026, 7, 1));
        var unpriced = Subscription("omega-12-months", "Omega 12 months", days: 360);
        await Seed(month, retired, upcoming, unpriced);

        var plan = await Plan(accountCount: 1, months: 3);

        Assert.Equal(Usd(60m), plan.Now.Total);
    }

    [Fact]
    public async Task A_product_that_left_the_catalogue_has_no_offer_even_in_a_sale()
    {
        var month = Subscription("omega-1-month", "Omega 1 month", days: 30, usd: 20m);
        var gone = Subscription("omega-2-months", "Omega 2 months", days: 60, usd: 1m);
        gone.IsActive = false;
        await Seed(month, gone, SaleOf(Yesterday, Tomorrow, (gone, Dollars(1m))));

        var plan = await Plan(accountCount: 1, months: 2);

        Assert.Equal(Usd(40m), plan.Now.Total);
    }

    [Theory]
    [InlineData("USD", "omega-usd-and-eur", 60)]
    [InlineData("EUR", "omega-eur-only", 15)]
    public async Task Only_prices_in_the_requested_currency_are_used(string currency, string expected, int total)
    {
        var both = Subscription("omega-usd-and-eur", "Omega 1 month", days: 30, usd: 20m, eur: 18m);
        var eurOnly = Subscription("omega-eur-only", "Omega 1 month (EUR)", days: 30, eur: 5m);
        var forPlex = new Product(
            "omega-for-plex", "Omega for PLEX", Store.NewEdenStore, ProductKind.OmegaSub,
            [ProductContent.Of(ContentType.OmegaDays, 30)]);
        forPlex.AddListPrice(new Money(1m, Currency.PLEX), LongAgo);
        await Seed(both, eurOnly, forPlex);

        var plan = await Plan(accountCount: 1, months: 3, currency);

        var row = plan.Now;
        Assert.Equal(new MoneyJson(total, currency), row.Total);
        Assert.Equal(new MoneyJson(total / 3m, currency), row.CostPerAccountMonth);
        var purchase = Assert.Single(Assert.Single(row.Accounts).Purchases);
        Assert.Equal((expected, currency), (purchase.Product.Slug, purchase.Price.Currency));
    }

    [Fact]
    public async Task Only_direct_subscriptions_without_a_purchase_limit_are_planned_with()
    {
        var direct = Subscription("omega-1-month", "Omega 1 month", days: 30, usd: 20m);
        var bundle = new Product(
            "omega-bundle", "Omega bundle", Store.AccountStore, ProductKind.Bundle,
            [ProductContent.Of(ContentType.OmegaDays, 30), ProductContent.Of(ContentType.Plex, 500)]);
        bundle.AddListPrice(Dollars(1m), LongAgo);
        var onceOnly = new Product(
            "omega-once", "Omega once per account", Store.AccountStore, ProductKind.OmegaSub,
            [ProductContent.Of(ContentType.OmegaDays, 30)], purchaseLimitPerAccount: 1);
        onceOnly.AddListPrice(Dollars(1m), LongAgo);
        await Seed(direct, bundle, onceOnly);

        var plan = await Plan(accountCount: 1, months: 2);

        Assert.Equal(Usd(40m), plan.Now.Total);
    }

    [Fact]
    public async Task Of_equally_cheap_plans_the_one_with_the_fewest_purchases_wins()
    {
        await Seed(
            Subscription("a-omega-1-month", "Omega 1 month", days: 30, usd: 20m),
            Subscription("b-omega-2-months", "Omega 2 months", days: 60, usd: 40m));

        var plan = await Plan(accountCount: 1, months: 2);

        var purchase = Assert.Single(Assert.Single(plan.Now.Accounts).Purchases);
        Assert.Equal(("b-omega-2-months", 1), (purchase.Product.Slug, purchase.Quantity));
    }

    [Fact]
    public async Task Of_plans_equal_in_cost_and_purchases_the_first_by_product_slug_wins()
    {
        // Seeded out of order, so the order of the database can't be what decides.
        await Seed(
            Subscription("omega-c", "Omega C", days: 30, usd: 20m),
            Subscription("omega-a", "Omega A", days: 30, usd: 20m),
            Subscription("omega-b", "Omega B", days: 30, usd: 20m));

        var plan = await Plan(accountCount: 3, months: 2);

        Assert.All(plan.Now.Accounts, account =>
        {
            var purchase = Assert.Single(account.Purchases);
            Assert.Equal(("omega-a", 2), (purchase.Product.Slug, purchase.Quantity));
        });
    }

    [Fact]
    public async Task The_same_inputs_always_give_the_same_response()
    {
        await Seed(
            Subscription("omega-1-month", "Omega 1 month", days: 30, usd: 20m),
            Subscription("omega-2-months", "Omega 2 months", days: 60, usd: 40m),
            Subscription("omega-3-months", "Omega 3 months", days: 90, usd: 60m));

        var first = await Post(accountCount: 4, months: 7);
        var second = await Post(accountCount: 4, months: 7);

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(await first.Content.ReadAsStringAsync(Ct), await second.Content.ReadAsStringAsync(Ct));
    }

    [Fact]
    public async Task PLEX_on_hand_is_accepted_and_does_not_change_a_plan_of_direct_subscriptions()
    {
        await Seed(Subscription("omega-1-month", "Omega 1 month", days: 30, usd: 20m));

        var plan = await Plan(accountCount: 1, months: 1, plexOnHand: 1_000_000);

        Assert.Equal(Usd(20m), plan.Now.Total);
    }

    [Fact]
    public async Task The_largest_inputs_are_planned()
    {
        await Seed(Subscription("omega-1-month", "Omega 1 month", days: 30, usd: 20m));

        var plan = await Plan(accountCount: 50, months: 36, plexOnHand: 1_000_000_000);

        var row = plan.Now;
        Assert.Equal(Usd(36_000m), row.Total);
        Assert.Equal(50, row.Accounts.Length);
    }

    [Theory]
    [InlineData("currency", "null")]
    [InlineData("currency", "\"PLEX\"")]
    [InlineData("currency", "\"GBP\"")]
    [InlineData("accountCount", "null")]
    [InlineData("accountCount", "0")]
    [InlineData("accountCount", "-1")]
    [InlineData("accountCount", "51")]
    [InlineData("accountCount", "1.5")]
    [InlineData("months", "null")]
    [InlineData("months", "0")]
    [InlineData("months", "-1")]
    [InlineData("months", "37")]
    [InlineData("plexOnHand", "null")]
    [InlineData("plexOnHand", "-1")]
    [InlineData("plexOnHand", "1000000001")]
    public async Task Invalid_inputs_are_rejected_with_a_reason(string field, string value)
    {
        var body = new JsonObject
        {
            ["currency"] = "USD",
            ["accountCount"] = 1,
            ["months"] = 12,
            ["plexOnHand"] = 0,
        };
        body[field] = JsonNode.Parse(value);
        using var client = _factory.CreateBrowserClient();

        var response = await client.Post(Path, body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.NotEmpty(await response.FieldErrors(field));
    }

    [Theory]
    [InlineData("USD")]
    [InlineData("EUR")]
    public async Task A_need_no_offer_can_cover_is_a_problem_that_says_so(string currency)
    {
        // A product with no price, and one priced for PLEX only.
        var forPlex = new Product(
            "omega-for-plex", "Omega for PLEX", Store.NewEdenStore, ProductKind.OmegaSub,
            [ProductContent.Of(ContentType.OmegaDays, 30)]);
        forPlex.AddListPrice(new Money(500m, Currency.PLEX), LongAgo);
        await Seed(forPlex, Subscription("omega-1-month", "Omega 1 month", days: 30));

        var response = await Post(accountCount: 1, months: 1, currency);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("need_not_covered", await response.ProblemCode());
        var problem = (await response.Content.ReadFromJsonAsync<ProblemJson>(Ct))!;
        Assert.Equal("These accounts can't be covered at today's prices.", problem.Title);
        Assert.Equal($"No Omega subscription has a price in {currency} today.", problem.Detail);
    }

    [Fact]
    public async Task The_plan_says_when_each_store_was_last_checked()
    {
        // Seeded out of order, so the order of the database can't be what decides.
        await Seed(
            Subscription("omega-1-month", "Omega 1 month", days: 30, usd: 20m),
            new StoreCheck(Store.AccountStore, Utc("2026-06-01T09:00:00Z")),
            new StoreCheck(Store.AccountStore, Utc("2026-06-14T18:30:00Z")),
            new StoreCheck(Store.AccountStore, Utc("2026-05-20T09:00:00Z")),
            new StoreCheck(Store.NewEdenStore, Utc("2026-06-10T07:00:00+02:00")),
            new StoreCheck(Store.NewEdenStore, Utc("2026-04-01T00:00:00Z")));

        var plan = await Plan(accountCount: 1, months: 1);

        Assert.Equal(
            [
                new StoreCheckJson("AccountStore", Utc("2026-06-14T18:30:00Z")),
                new StoreCheckJson("NewEdenStore", Utc("2026-06-10T05:00:00Z")),
            ],
            plan.StoreChecks);
    }

    [Fact]
    public async Task A_store_that_was_never_checked_has_no_check_time()
    {
        await Seed(
            Subscription("omega-1-month", "Omega 1 month", days: 30, usd: 20m),
            new StoreCheck(Store.NewEdenStore, Utc("2026-06-10T05:00:00Z")));

        var plan = await Plan(accountCount: 1, months: 1);

        Assert.Equal(
            [
                new StoreCheckJson("AccountStore", null),
                new StoreCheckJson("NewEdenStore", Utc("2026-06-10T05:00:00Z")),
            ],
            plan.StoreChecks);
    }

    [Fact]
    public async Task A_request_without_the_CSRF_header_is_refused()
    {
        await Seed(Subscription("omega-1-month", "Omega 1 month", days: 30, usd: 20m));
        using var client = _factory.CreateClient();

        var response = await client.Post(Path, new { currency = "USD", accountCount = 1, months = 1, plexOnHand = 0 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("missing_csrf_header", await response.ProblemCode());
    }

    private DateTimeOffset Yesterday => _factory.Clock.GetUtcNow().AddDays(-1);

    private DateTimeOffset Tomorrow => _factory.Clock.GetUtcNow().AddDays(1);

    private static DateTimeOffset Utc(string moment) =>
        DateTimeOffset.Parse(moment, CultureInfo.InvariantCulture).ToUniversalTime();

    private static Money Dollars(decimal amount) => new(amount, Currency.USD);

    private static Sale SaleOf(DateTimeOffset startsAt, DateTimeOffset? endsAt, params (Product, Money)[] items)
    {
        var sale = new Sale("Sale", startsAt, endsAt);
        foreach (var (product, price) in items)
        {
            sale.AddItem(product, price);
        }

        return sale;
    }

    private static MoneyJson Usd(decimal amount) => new(amount, "USD");

    /// <summary>A direct Omega subscription with a list price in each currency given.</summary>
    private static Product Subscription(string slug, string name, int days, decimal? usd = null, decimal? eur = null)
    {
        var product = new Product(
            slug, name, Store.AccountStore, ProductKind.OmegaSub, [ProductContent.Of(ContentType.OmegaDays, days)]);
        if (usd is { } dollars)
        {
            product.AddListPrice(new Money(dollars, Currency.USD), LongAgo);
        }

        if (eur is { } euros)
        {
            product.AddListPrice(new Money(euros, Currency.EUR), LongAgo);
        }

        return product;
    }

    private async Task Seed(params object[] entities)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.AddRange(entities);
        await db.SaveChangesAsync(Ct);
    }

    private async Task<HttpResponseMessage> Post(int accountCount, int months, string currency = "USD", int plexOnHand = 0)
    {
        using var client = _factory.CreateBrowserClient();
        return await client.Post(Path, new { currency, accountCount, months, plexOnHand });
    }

    private async Task<PlanJson> Plan(int accountCount, int months, string currency = "USD", int plexOnHand = 0)
    {
        var response = await Post(accountCount, months, currency, plexOnHand);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<PlanJson>(Ct))!;
    }

    // The JSON shape the API promises, independent of its own DTOs.
    private sealed record PlanJson(RowJson[] Rows, StoreCheckJson[] StoreChecks)
    {
        public RowJson Now => Assert.Single(Rows, row => row.Kind == "now");
    }

    private sealed record StoreCheckJson(string Store, DateTimeOffset? CheckedAt);

    private sealed record RowJson(
        string Kind,
        string Label,
        SaleJson? Sale,
        bool Coverable,
        MoneyJson? Total,
        MoneyJson? CostPerAccountMonth,
        MoneyJson? DifferenceToNow,
        AccountJson[] Accounts);

    private sealed record SaleJson(
        Guid Id,
        string Title,
        DateTimeOffset StartsAt,
        DateTimeOffset? EndsAt,
        bool StartIsApproximate,
        bool EndIsApproximate);

    private sealed record AccountJson(int AccountNumber, PurchaseJson[] Purchases, int ExtraDays);

    private sealed record PurchaseJson(ProductJson Product, string Store, int Quantity, MoneyJson Price);

    private sealed record ProductJson(string Slug, string Name);

    private sealed record MoneyJson(decimal Amount, string Currency);

    private sealed record ProblemJson(string Title, string Detail);
}
