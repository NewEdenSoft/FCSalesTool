using FCSalesTool.Domain.Pricing;

namespace FCSalesTool.Domain.Sales;

/// <summary>Thrown when a sale would get a second price for one product in one currency.</summary>
public sealed class DuplicateSaleItemException(string saleTitle, string productSlug, Currency currency)
    : InvalidOperationException($"{saleTitle} already has a {currency} price for {productSlug}.");
