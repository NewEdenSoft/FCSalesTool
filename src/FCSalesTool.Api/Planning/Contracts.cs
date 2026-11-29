using FCSalesTool.Api.Common;
using FCSalesTool.Application.Planning;
using FCSalesTool.Domain.Catalogue;
using FCSalesTool.Domain.Pricing;
using FCSalesTool.Domain.Sales;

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

/// <param name="Kind">Which set of prices the row is at: "now", "list" or "sale".</param>
/// <param name="Label">The row's name for display; of a sale row, its event tag.</param>
/// <param name="Sale">The sale whose prices these are; <c>null</c> unless the row is a sale.</param>
/// <param name="Coverable">
/// Whether the offers at these prices can cover the need. When they can't, the amounts are <c>null</c> and
/// there are no accounts.
/// </param>
/// <param name="DifferenceToNow">The total minus the "now" total: negative when these prices cost less.</param>
/// <param name="Accounts">A shopping list for every account.</param>
public sealed record ComparisonRowResponse(
    string Kind,
    string Label,
    SaleResponse? Sale,
    bool Coverable,
    MoneyResponse? Total,
    MoneyResponse? CostPerAccountMonth,
    MoneyResponse? DifferenceToNow,
    IReadOnlyList<AccountPlanResponse> Accounts)
{
    internal static ComparisonRowResponse From(ComparisonRow row) => new(
        KindName(row.Kind),
        row.Label,
        row.Sale is { } sale ? SaleResponse.From(sale) : null,
        row.Cost is not null,
        Amount(row.Cost?.Total),
        Amount(row.Cost?.CostPerAccountMonth),
        Amount(row.Cost?.DifferenceToNow),
        row.Cost?.Accounts.Select(AccountPlanResponse.From).ToList() ?? []);

    private static MoneyResponse? Amount(Money? money) => money is null ? null : MoneyResponse.From(money);

    private static string KindName(ComparisonRowKind kind) => kind switch
    {
        ComparisonRowKind.Now => "now",
        ComparisonRowKind.List => "list",
        ComparisonRowKind.Sale => "sale",
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
    };
}

/// <summary>The sale a comparison row takes its prices from.</summary>
/// <param name="EndsAt"><c>null</c> only while the sale is live and no end is known.</param>
/// <param name="StartIsApproximate">Whether <paramref name="StartsAt"/> is an estimate.</param>
/// <param name="EndIsApproximate">Whether <paramref name="EndsAt"/> is an estimate.</param>
public sealed record SaleResponse(
    Guid Id,
    string Title,
    DateTimeOffset StartsAt,
    DateTimeOffset? EndsAt,
    bool StartIsApproximate,
    bool EndIsApproximate)
{
    internal static SaleResponse From(Sale sale) => new(
        sale.Id, sale.Title, sale.StartsAt, sale.EndsAt, sale.StartIsApproximate, sale.EndIsApproximate);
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
