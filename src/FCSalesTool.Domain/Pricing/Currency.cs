namespace FCSalesTool.Domain.Pricing;

/// <summary>What a price is paid in: real money in the Account store, PLEX in the New Eden Store.</summary>
/// <remarks>
/// Users only ever choose a real-money currency (ADR 0005); a product's store fixes which
/// currencies its prices may use.
/// </remarks>
public enum Currency
{
    EUR,
    USD,
    PLEX,
}
