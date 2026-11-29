namespace FCSalesTool.Domain.Pricing;

/// <summary>Thrown when amounts in different currencies are combined or ordered.</summary>
public sealed class CurrencyMismatchException(Currency left, Currency right)
    : InvalidOperationException($"Can't mix currencies: {left} and {right}.");
