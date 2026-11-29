using FCSalesTool.Application.Offers;
using FCSalesTool.Domain.Catalogue;
using FCSalesTool.Domain.Pricing;

namespace FCSalesTool.Application.Tests.Planning;

/// <summary>Offers made up for solver tests.</summary>
internal static class SolverOffers
{
    public static Offer Subscription(string slug, int days, decimal price, Currency currency = Currency.USD)
    {
        var product = new Product(
            slug, slug, Store.AccountStore, ProductKind.OmegaSub, [ProductContent.Of(ContentType.OmegaDays, days)]);
        return new Offer(product, new Money(price, currency), product.Contents);
    }
}
