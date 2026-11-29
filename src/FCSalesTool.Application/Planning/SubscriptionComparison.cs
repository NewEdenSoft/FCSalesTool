using FCSalesTool.Domain.Pricing;
using FCSalesTool.Domain.Sales;

namespace FCSalesTool.Application.Planning;

/// <summary>The same need priced at one or more sets of prices, side by side (docs/PLAN.md §5.2).</summary>
public sealed record SubscriptionComparison(IReadOnlyList<ComparisonRow> Rows);

/// <summary>Which set of prices a row is at.</summary>
public enum ComparisonRowKind
{
    /// <summary>Today's offers.</summary>
    Now,

    /// <summary>List prices, as if no sale were running.</summary>
    List,

    /// <summary>The prices of the last sale of an event tag.</summary>
    Sale,
}

/// <summary>The need at one set of prices.</summary>
/// <param name="Sale">The sale whose prices these are; <c>null</c> unless <paramref name="Kind"/> is a sale.</param>
/// <param name="Cost">What covering the need costs; <c>null</c> when the offers at these prices can't cover it.</param>
public sealed record ComparisonRow(ComparisonRowKind Kind, string Label, Sale? Sale, RowCost? Cost);

/// <summary>The cheapest way to cover the need at one row's prices.</summary>
/// <param name="DifferenceToNow">
/// <paramref name="Total"/> minus the total of the "now" row: negative when these prices cost less.
/// </param>
public sealed record RowCost(
    Money Total,
    Money CostPerAccountMonth,
    Money DifferenceToNow,
    IReadOnlyList<AccountPlan> Accounts);

/// <summary>One account's shopping list.</summary>
/// <param name="AccountNumber">Counts from 1.</param>
/// <param name="Purchases">What to buy for the account.</param>
/// <param name="ExtraDays">Days of Omega the purchases give beyond what is needed.</param>
public sealed record AccountPlan(int AccountNumber, IReadOnlyList<Purchase> Purchases, int ExtraDays);
