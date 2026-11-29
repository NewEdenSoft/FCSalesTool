using FCSalesTool.Api.Common;
using FCSalesTool.Application.Planning;
using FCSalesTool.Domain.Catalogue;

namespace FCSalesTool.Api.Planning;

/// <param name="Rows">The comparison: the same need priced at one or more sets of prices.</param>
/// <param name="StoreChecks">The latest store check of every store, which says how fresh its prices are.</param>
public sealed record SubscriptionPlanResponse(
    IReadOnlyList<ComparisonRowResponse> Rows,
    IReadOnlyList<StoreCheckResponse> StoreChecks)
{
    internal static SubscriptionPlanResponse From(
        SubscriptionComparison comparison, IReadOnlyDictionary<Store, DateTimeOffset?> latestChecks) => new(
        comparison.Rows.Select(ComparisonRowResponse.From).ToList(),
        latestChecks.OrderBy(check => check.Key).Select(check => StoreCheckResponse.From(check.Key, check.Value))
            .ToList());
}

/// <param name="Store">"AccountStore" or "NewEdenStore".</param>
/// <param name="CheckedAt">When the store's prices were last confirmed, in UTC; <c>null</c> if never.</param>
public sealed record StoreCheckResponse(string Store, DateTimeOffset? CheckedAt)
{
    internal static StoreCheckResponse From(Store store, DateTimeOffset? checkedAt) =>
        new(store.ToString(), checkedAt);
}

/// <param name="Kind">Which set of prices the row is at: "now".</param>
/// <param name="Label">The row's name for display.</param>
/// <param name="Accounts">A shopping list for every account.</param>
public sealed record ComparisonRowResponse(
    string Kind,
    string Label,
    MoneyResponse Total,
    MoneyResponse CostPerAccountMonth,
    IReadOnlyList<AccountPlanResponse> Accounts)
{
    internal static ComparisonRowResponse From(ComparisonRow row) => new(
        KindName(row.Kind),
        row.Label,
        MoneyResponse.From(row.Total),
        MoneyResponse.From(row.CostPerAccountMonth),
        row.Accounts.Select(AccountPlanResponse.From).ToList());

    private static string KindName(ComparisonRowKind kind) => kind switch
    {
        ComparisonRowKind.Now => "now",
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
    };
}

/// <param name="AccountNumber">Counts from 1.</param>
/// <param name="ExtraDays">Days of Omega the purchases give beyond what is needed.</param>
public sealed record AccountPlanResponse(int AccountNumber, IReadOnlyList<PurchaseResponse> Purchases, int ExtraDays)
{
    internal static AccountPlanResponse From(AccountPlan account) => new(
        account.AccountNumber, account.Purchases.Select(PurchaseResponse.From).ToList(), account.ExtraDays);
}

/// <param name="Store">"AccountStore" or "NewEdenStore".</param>
/// <param name="Price">The price of one; the purchase costs <paramref name="Quantity"/> times this.</param>
public sealed record PurchaseResponse(ProductResponse Product, string Store, int Quantity, MoneyResponse Price)
{
    internal static PurchaseResponse From(Purchase purchase) => new(
        new ProductResponse(purchase.Offer.Product.Slug, purchase.Offer.Product.Name),
        purchase.Offer.Product.Store.ToString(),
        purchase.Quantity,
        MoneyResponse.From(purchase.Offer.Price));
}

public sealed record ProductResponse(string Slug, string Name);
