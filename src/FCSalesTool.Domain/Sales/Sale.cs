using System.Linq.Expressions;
using FCSalesTool.Domain.Catalogue;
using FCSalesTool.Domain.Pricing;

namespace FCSalesTool.Domain.Sales;

/// <summary>A discount event as CCP announces it, with one start and one end.</summary>
/// <remarks>
/// Discounts ending on different dates are separate sales. A past sale stays on record as history.
/// </remarks>
public sealed class Sale
{
    public const int TitleMaxLength = 200;
    public const int SourceUrlMaxLength = 2048;

    private readonly List<SaleItem> _items = [];

    // For EF Core, which fills the properties and collections itself.
    private Sale()
    {
        Title = null!;
        Notes = null!;
    }

    public Sale(
        string title,
        DateTimeOffset startsAt,
        DateTimeOffset? endsAt = null,
        bool startIsApproximate = false,
        bool endIsApproximate = false,
        Guid? eventTagId = null,
        string? sourceUrl = null,
        string notes = "")
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        title = title.Trim();
        if (title.Length > TitleMaxLength)
        {
            throw new ArgumentException($"A title has at most {TitleMaxLength} characters.", nameof(title));
        }

        if (endsAt <= startsAt)
        {
            throw new ArgumentException("A sale ends after it starts.", nameof(endsAt));
        }

        if (endsAt is null && endIsApproximate)
        {
            throw new ArgumentException("An end that isn't known can't be approximate.", nameof(endIsApproximate));
        }

        Title = title;
        StartsAt = startsAt.ToUniversalTime();
        EndsAt = endsAt?.ToUniversalTime();
        StartIsApproximate = startIsApproximate;
        EndIsApproximate = endIsApproximate;
        EventTagId = eventTagId;
        SourceUrl = WebAddress(sourceUrl);
        Notes = notes;
    }

    public Guid Id { get; private set; } = Guid.NewGuid();

    public string Title { get; private set; }

    /// <summary>The moment the sale starts, in UTC.</summary>
    public DateTimeOffset StartsAt { get; private set; }

    /// <summary>
    /// The moment the sale is over, in UTC; <c>null</c> only while the sale is live and no end is known.
    /// </summary>
    public DateTimeOffset? EndsAt { get; private set; }

    /// <summary>Whether <see cref="StartsAt"/> is an estimate, such as one taken from a store snapshot.</summary>
    public bool StartIsApproximate { get; private set; }

    /// <summary>Whether <see cref="EndsAt"/> is an estimate.</summary>
    public bool EndIsApproximate { get; private set; }

    /// <summary>The recurring occasion the sale belongs to, if any.</summary>
    public Guid? EventTagId { get; private set; }

    /// <summary>Where the sale was announced or recorded.</summary>
    public string? SourceUrl { get; private set; }

    public string Notes { get; private set; }

    public IReadOnlyList<SaleItem> Items => _items;

    /// <summary>Whether the sale is running at <paramref name="at"/>: from its start until its end.</summary>
    public bool IsActiveAt(DateTimeOffset at) => StartsAt <= at && (EndsAt is null || at < EndsAt);

    /// <summary>The <see cref="IsActiveAt"/> rule as a filter the database can run.</summary>
    public static Expression<Func<Sale, bool>> ActiveAt(DateTimeOffset at) =>
        sale => sale.StartsAt <= at && (sale.EndsAt == null || at < sale.EndsAt);

    /// <summary>Records what a product costs during the sale, and anything the sale adds to it.</summary>
    /// <exception cref="DuplicateSaleItemException">
    /// The sale already has a price for the product in that currency.
    /// </exception>
    public SaleItem AddItem(Product product, Money price, IEnumerable<ProductContent>? bonusContents = null)
    {
        product.RequireValidPrice(price);

        if (_items.Any(i => i.ProductId == product.Id && i.Price.Currency == price.Currency))
        {
            throw new DuplicateSaleItemException(Title, product.Slug, price.Currency);
        }

        var item = new SaleItem(Id, product.Id, price, bonusContents ?? []);
        _items.Add(item);
        return item;
    }

    private static string? WebAddress(string? sourceUrl)
    {
        if (string.IsNullOrWhiteSpace(sourceUrl))
        {
            return null;
        }

        sourceUrl = sourceUrl.Trim();
        if (sourceUrl.Length > SourceUrlMaxLength
            || !Uri.TryCreate(sourceUrl, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp))
        {
            throw new ArgumentException(
                $"A source is an http or https address of at most {SourceUrlMaxLength} characters.",
                nameof(sourceUrl));
        }

        return sourceUrl;
    }
}
