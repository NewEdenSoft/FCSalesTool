using FCSalesTool.Domain.Pricing;

namespace FCSalesTool.Application.Planning;

/// <summary>The same need priced at one or more sets of prices, side by side (docs/PLAN.md §5.2).</summary>
public sealed record SubscriptionComparison(IReadOnlyList<ComparisonRow> Rows);

/// <summary>Which set of prices a row is at.</summary>
public enum ComparisonRowKind
{
    /// <summary>Today's offers.</summary>
    Now,
}

/// <summary>The cheapest way to cover the need at one set of prices.</summary>
public sealed record ComparisonRow(
    ComparisonRowKind Kind,
    string Label,
    Money Total,
    Money CostPerAccountMonth,
    IReadOnlyList<AccountPlan> Accounts);

/// <summary>One account's shopping list.</summary>
/// <param name="AccountNumber">Counts from 1.</param>
/// <param name="Purchases">What to buy for the account.</param>
/// <param name="ExtraDays">Days of Omega the purchases give beyond what is needed.</param>
public sealed record AccountPlan(int AccountNumber, IReadOnlyList<Purchase> Purchases, int ExtraDays);
