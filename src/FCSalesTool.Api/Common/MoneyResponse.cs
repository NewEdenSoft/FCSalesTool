using FCSalesTool.Domain.Pricing;

namespace FCSalesTool.Api.Common;

/// <summary>A price as the API sends it: the unrounded amount and the currency code.</summary>
/// <param name="Currency">"EUR", "USD" or "PLEX".</param>
public sealed record MoneyResponse(decimal Amount, string Currency)
{
    internal static MoneyResponse From(Money money) => new(money.Amount, money.Currency.ToString());
}
