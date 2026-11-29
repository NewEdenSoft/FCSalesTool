using FCSalesTool.Domain.Catalogue;
using FCSalesTool.Domain.Planning;
using FCSalesTool.Domain.Pricing;

namespace FCSalesTool.Application.Offers;

/// <summary>A product as it can be bought at one set of prices. Derived, never stored (ADR 0001).</summary>
/// <param name="Product">What is bought.</param>
/// <param name="Price">What one costs.</param>
/// <param name="Contents">What one gets you: the product's contents, and in a sale its bonus contents too.</param>
public sealed record Offer(Product Product, Money Price, IReadOnlyList<ProductContent> Contents)
{
    /// <summary>Days of Omega time in one.</summary>
    public int OmegaDays => Quantity(ContentType.OmegaDays);

    /// <summary>
    /// The <b>Unit cost</b> of the offer's Omega time: the price of <see cref="PlannerInputs.DaysPerMonth"/> days,
    /// in <see cref="Price"/>'s currency and unrounded. <c>null</c> for an offer without Omega time, and for one
    /// that also holds PLEX, which would have to be valued first (docs/PLAN.md §3.3).
    /// </summary>
    public Money? CostPerMonth => OmegaDays > 0 && Quantity(ContentType.Plex) == 0
        ? Price with { Amount = Price.Amount * PlannerInputs.DaysPerMonth / OmegaDays }
        : null;

    private int Quantity(ContentType contentType) =>
        Contents.Where(c => c.ContentType == contentType).Sum(c => c.Quantity);
}
