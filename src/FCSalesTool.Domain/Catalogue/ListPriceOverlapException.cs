using FCSalesTool.Domain.Pricing;

namespace FCSalesTool.Domain.Catalogue;

/// <summary>Thrown when a product would get two list prices in one currency on the same day.</summary>
public sealed class ListPriceOverlapException(string productSlug, Currency currency, ListPrice existing)
    : InvalidOperationException(
        $"{productSlug} already has a {currency} list price from {existing.ValidFrom:yyyy-MM-dd} " +
        (existing.ValidTo is { } to ? $"to {to:yyyy-MM-dd}." : "with no end date."));
