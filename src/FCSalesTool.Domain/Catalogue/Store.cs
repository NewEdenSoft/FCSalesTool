using FCSalesTool.Domain.Pricing;

namespace FCSalesTool.Domain.Catalogue;

/// <summary>Where a <see cref="Product"/> is sold.</summary>
public enum Store
{
    /// <summary>CCP's web store, for real money.</summary>
    AccountStore,

    /// <summary>The in-game store, for PLEX.</summary>
    NewEdenStore,
}

public static class StoreCurrencies
{
    /// <summary>Whether prices in <paramref name="store"/> may be in <paramref name="currency"/> (ADR 0005).</summary>
    public static bool SellsIn(this Store store, Currency currency) => store switch
    {
        Store.AccountStore => currency is Currency.EUR or Currency.USD,
        Store.NewEdenStore => currency is Currency.PLEX,
        _ => false,
    };
}
