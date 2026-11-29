using FCSalesTool.Domain.Catalogue;
using FCSalesTool.Domain.Pricing;
using FCSalesTool.Domain.Sales;
using FCSalesTool.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace FCSalesTool.Api.Tests;

/// <summary>The comparison: the same need priced at list prices and at the prices of recent sales.</summary>
public sealed partial class PlannerEndpointTests
{
    [Fact]
    public async Task During_a_sale_the_need_is_also_priced_at_list_prices_with_the_difference_to_now()
    {
        var month = Subscription("omega-1-month", "Omega 1 month", days: 30, usd: 14m);
        var year = Subscription("omega-12-months", "Omega 12 months", days: 360, usd: 180m);
        await Seed(month, year, SaleOf(Yesterday, Tomorrow, (year, Dollars(120m))));

        var plan = await Plan(accountCount: 2, months: 12);

        Assert.Equal(["now", "list"], plan.Rows.Select(r => r.Kind));
        Assert.Equal((Usd(240m), Usd(0m)), (plan.Now.Total, plan.Now.DifferenceToNow));
        var list = plan.Rows[1];
        Assert.Equal(("List prices", true), (list.Label, list.Coverable));
        Assert.Null(list.Sale);
        // Without the sale, twelve single months are cheaper than the year.
        Assert.Equal(Usd(336m), list.Total);
        Assert.Equal(Usd(14m), list.CostPerAccountMonth);
        Assert.Equal(Usd(96m), list.DifferenceToNow);
        Assert.All(list.Accounts, account => Assert.Equal(
            [("omega-1-month", 12, Usd(14m))],
            account.Purchases.Select(p => (p.Product.Slug, p.Quantity, p.Price))));
    }

    [Fact]
    public async Task The_last_sale_of_an_event_tag_gets_a_row_that_names_it_and_prices_the_need_at_its_prices()
    {
        var month = Subscription("omega-1-month", "Omega 1 month", days: 30, usd: 14m);
        var year = Subscription("omega-12-months", "Omega 12 months", days: 360, usd: 180m);
        var blackFriday = await TaggedSale(
            "Black Friday", "Black Friday 2025", "2025-11-27T11:00:00Z", "2025-12-02T11:00:00Z", (year, Dollars(96m)));
        await Seed(month, year, blackFriday);

        var plan = await Plan(accountCount: 2, months: 12);

        Assert.Equal(["now", "list", "sale"], plan.Rows.Select(r => r.Kind));
        var row = plan.Rows[2];
        Assert.Equal(("Black Friday", true), (row.Label, row.Coverable));
        Assert.Equal(
            new SaleJson(
                blackFriday.Id, "Black Friday 2025",
                Utc("2025-11-27T11:00:00Z"), Utc("2025-12-02T11:00:00Z"), false, false),
            row.Sale);
        Assert.Equal(Usd(192m), row.Total);
        Assert.Equal(Usd(8m), row.CostPerAccountMonth);
        // Today's cheapest is 24 single months for 336.
        Assert.Equal(Usd(-144m), row.DifferenceToNow);
        Assert.Equal([1, 2], row.Accounts.Select(a => a.AccountNumber));
        Assert.All(row.Accounts, account => Assert.Equal(
            [("omega-12-months", 1, Usd(96m))],
            account.Purchases.Select(p => (p.Product.Slug, p.Quantity, p.Price))));
    }

    [Fact]
    public async Task Only_the_most_recent_started_sale_of_each_event_tag_gets_a_row_the_latest_first()
    {
        var month = Subscription("omega-1-month", "Omega 1 month", days: 30, usd: 20m);
        await Seed(
            month,
            await TaggedSale("Black Friday", "Black Friday 2024", "2024-11-28T11:00:00Z", "2024-12-03T11:00:00Z", (month, Dollars(1m))),
            await TaggedSale("Black Friday", "Black Friday 2025", "2025-11-27T11:00:00Z", "2025-12-02T11:00:00Z", (month, Dollars(15m))),
            await TaggedSale("Summer", "Summer 2025", "2025-07-01T11:00:00Z", "2025-07-08T11:00:00Z", (month, Dollars(17m))),
            // Announced but not started, so the year before is still the last one.
            await TaggedSale("Summer", "Summer 2026", "2026-06-15T12:00:01Z", "2026-06-22T11:00:00Z", (month, Dollars(2m))),
            // Starting this moment.
            await TaggedSale("Other", "Flash sale", "2026-06-15T12:00:00Z", null, (month, Dollars(19m))),
            await TaggedSale("Christmas", "Christmas 2025", "2025-12-18T11:00:00Z", "2026-01-06T11:00:00Z", (month, Dollars(16m))),
            // A sale without an event tag has no row.
            SaleOf(Utc("2026-03-01T11:00:00Z"), Utc("2026-03-08T11:00:00Z"), (month, Dollars(3m))));

        var plan = await Plan(accountCount: 1, months: 1);

        Assert.Equal(
            [
                ("Other", "Flash sale", Usd(19m)),
                ("Christmas", "Christmas 2025", Usd(16m)),
                ("Black Friday", "Black Friday 2025", Usd(15m)),
                ("Summer", "Summer 2025", Usd(17m)),
            ],
            plan.Rows.Where(r => r.Kind == "sale").Select(r => (r.Label, r.Sale!.Title, r.Total!)));
    }

    [Fact]
    public async Task A_sale_row_uses_that_sale_and_the_list_prices_of_the_day_it_started()
    {
        var month = Subscription("omega-1-month", "Omega 1 month", days: 30);
        month.AddListPrice(Dollars(10m), LongAgo, new DateOnly(2025, 12, 31));
        month.AddListPrice(Dollars(20m), new DateOnly(2026, 1, 1));
        var quarter = Subscription("omega-3-months", "Omega 3 months", days: 90, usd: 100m);
        // Cheap, but not on the market yet when the sale started.
        var later = Subscription("omega-4-months", "Omega 4 months", days: 120);
        later.AddListPrice(Dollars(1m), new DateOnly(2026, 1, 1), new DateOnly(2026, 5, 31));
        await Seed(
            month,
            quarter,
            later,
            await TaggedSale("Christmas", "Christmas 2025", "2025-12-31T23:00:00Z", "2026-01-06T11:00:00Z", (quarter, Dollars(25m))),
            // Neither a sale that ran at the same time nor one running today belongs to the row.
            SaleOf(Utc("2025-12-30T00:00:00Z"), Utc("2026-01-06T11:00:00Z"), (month, Dollars(1m))),
            SaleOf(Yesterday, Tomorrow, (month, Dollars(2m))));

        var plan = await Plan(accountCount: 1, months: 4);

        var row = Assert.Single(plan.Rows, r => r.Kind == "sale");
        Assert.Equal(Usd(35m), row.Total);
        Assert.Equal(
            [("omega-3-months", 1, Usd(25m)), ("omega-1-month", 1, Usd(10m))],
            Assert.Single(row.Accounts).Purchases.Select(p => (p.Product.Slug, p.Quantity, p.Price)));
        Assert.Equal(Usd(27m), row.DifferenceToNow);
    }

    [Fact]
    public async Task A_product_sold_only_during_a_sale_is_absent_from_the_list_prices_row()
    {
        var month = Subscription("omega-1-month", "Omega 1 month", days: 30, usd: 20m);
        var saleOnly = Subscription("omega-2-months", "Omega 2 months", days: 60);
        await Seed(month, saleOnly, SaleOf(Yesterday, Tomorrow, (saleOnly, Dollars(30m))));

        var plan = await Plan(accountCount: 1, months: 2);

        var list = Assert.Single(plan.Rows, r => r.Kind == "list");
        Assert.Equal((Usd(40m), Usd(10m)), (list.Total, list.DifferenceToNow));
        var purchase = Assert.Single(Assert.Single(list.Accounts).Purchases);
        Assert.Equal(("omega-1-month", 2), (purchase.Product.Slug, purchase.Quantity));
    }

    [Fact]
    public async Task A_list_or_sale_row_whose_prices_cannot_cover_the_need_stays_without_amounts()
    {
        var saleOnly = Subscription("omega-1-month", "Omega 1 month", days: 30);
        var christmas = await TaggedSale(
            "Christmas", "Christmas 2025", "2025-12-18T11:00:00Z", "2026-01-06T11:00:00Z");
        await Seed(saleOnly, christmas, SaleOf(Yesterday, Tomorrow, (saleOnly, Dollars(15m))));

        var plan = await Plan(accountCount: 1, months: 1);

        Assert.Equal(["now", "list", "sale"], plan.Rows.Select(r => r.Kind));
        Assert.Equal((true, Usd(15m)), (plan.Now.Coverable, plan.Now.Total));
        Assert.All(plan.Rows.Skip(1), row =>
        {
            Assert.False(row.Coverable);
            Assert.Null(row.Total);
            Assert.Null(row.CostPerAccountMonth);
            Assert.Null(row.DifferenceToNow);
            Assert.Empty(row.Accounts);
        });
        Assert.Equal(("Christmas", "Christmas 2025"), (plan.Rows[2].Label, plan.Rows[2].Sale!.Title));
    }

    [Fact]
    public async Task Sales_that_started_together_are_chosen_and_ordered_the_same_way_every_time()
    {
        const string Start = "2025-11-27T11:00:00Z";
        var month = Subscription("omega-1-month", "Omega 1 month", days: 30, usd: 20m);
        var sales = new List<object> { month };
        // Discounts ending on different dates are separate sales. The one ending last counts, and one without an
        // end yet is the latest of all.
        foreach (var (tag, title, endsAt) in new (string, string, string?)[]
        {
            ("Christmas", "Christmas A", "2025-12-01T11:00:00Z"),
            ("Christmas", "Christmas B", "2025-12-05T11:00:00Z"),
            ("Christmas", "Christmas C", "2025-12-03T11:00:00Z"),
            ("Black Friday", "Black Friday, first weekend", "2025-12-01T11:00:00Z"),
            ("Black Friday", "Black Friday, still open", null),
            // Ending together too: the first by title.
            ("Other", "Other C", "2025-12-01T11:00:00Z"),
            ("Other", "Other A", "2025-12-01T11:00:00Z"),
            ("Other", "Other B", "2025-12-01T11:00:00Z"),
        })
        {
            sales.Add(await TaggedSale(tag, title, Start, endsAt, (month, Dollars(15m))));
        }

        await Seed([.. sales]);

        var plan = await Plan(accountCount: 1, months: 1);

        // Rows of sales that started together are in the order of their event tags' names.
        Assert.Equal(
            ["Black Friday, still open", "Christmas B", "Other A"],
            plan.Rows.Where(r => r.Kind == "sale").Select(r => r.Sale!.Title));
    }

    [Theory]
    // 24 months before "now", to the second.
    [InlineData("2024-06-15T12:00:00Z", true)]
    [InlineData("2024-06-15T11:59:59Z", false)]
    public async Task A_sale_gets_a_row_only_when_it_started_within_the_last_24_months(string startsAt, bool hasRow)
    {
        var month = Subscription("omega-1-month", "Omega 1 month", days: 30, usd: 20m);
        await Seed(
            month,
            // It ends later; only the start is what counts.
            await TaggedSale("Summer", "Summer 2024", startsAt, "2024-07-01T11:00:00Z", (month, Dollars(15m))));

        var plan = await Plan(accountCount: 1, months: 1);

        Assert.Equal(hasRow, plan.Rows.Any(r => r.Kind == "sale"));
    }

    [Fact]
    public async Task A_sale_still_running_after_the_lookback_prices_now_but_has_no_row()
    {
        var month = Subscription("omega-1-month", "Omega 1 month", days: 30, usd: 20m);
        await Seed(
            month,
            await TaggedSale("Other", "Long sale", "2023-01-01T11:00:00Z", null, (month, Dollars(15m))));

        var plan = await Plan(accountCount: 1, months: 1);

        Assert.Equal(["now", "list"], plan.Rows.Select(r => r.Kind));
        Assert.Equal(Usd(15m), plan.Now.Total);
    }

    [Theory]
    [InlineData("6", new[] { "Five months ago" })]
    [InlineData("36", new[] { "Five months ago", "Seven months ago", "Thirty months ago" })]
    public async Task The_lookback_can_be_configured(string months, string[] withRows)
    {
        _factory.Settings["Planner:LookbackMonths"] = months;
        var month = Subscription("omega-1-month", "Omega 1 month", days: 30, usd: 20m);
        await Seed(
            month,
            await TaggedSale("Christmas", "Five months ago", "2026-01-15T12:00:00Z", "2026-01-20T12:00:00Z", (month, Dollars(15m))),
            await TaggedSale("Black Friday", "Seven months ago", "2025-11-15T12:00:00Z", "2025-11-20T12:00:00Z", (month, Dollars(15m))),
            await TaggedSale("Other", "Thirty months ago", "2023-12-15T12:00:00Z", "2023-12-20T12:00:00Z", (month, Dollars(15m))));

        var plan = await Plan(accountCount: 1, months: 1);

        Assert.Equal(withRows, plan.Rows.Where(r => r.Kind == "sale").Select(r => r.Sale!.Title));
    }

    [Theory]
    [InlineData("0")]
    [InlineData("1201")]
    public void The_app_does_not_start_with_a_lookback_outside_1_to_1200_months(string months)
    {
        _factory.Settings["Planner:LookbackMonths"] = months;

        var failure = Assert.Throws<OptionsValidationException>(() => _factory.CreateClient());

        Assert.Contains("Planner:LookbackMonths", failure.Message);
    }

    /// <summary>A sale of one of the event tags every database starts with.</summary>
    private async Task<Sale> TaggedSale(
        string tag, string title, string startsAt, string? endsAt, params (Product, Money)[] items)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var tagId = (await db.EventTags.SingleAsync(t => t.Name == tag, Ct)).Id;
        var sale = new Sale(title, Utc(startsAt), endsAt is null ? null : Utc(endsAt), eventTagId: tagId);
        foreach (var (product, price) in items)
        {
            sale.AddItem(product, price);
        }

        return sale;
    }
}
