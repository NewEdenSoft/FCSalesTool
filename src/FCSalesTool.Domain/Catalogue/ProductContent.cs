namespace FCSalesTool.Domain.Catalogue;

/// <summary>One part of what a <see cref="Product"/> contains, or of what a sale adds to it.</summary>
public sealed class ProductContent
{
    private ProductContent(ContentType contentType, int quantity, int? attributeBonus = null, int? durationHours = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);

        ContentType = contentType;
        Quantity = quantity;
        AttributeBonus = attributeBonus;
        DurationHours = durationHours;
    }

    public ContentType ContentType { get; private set; }

    /// <summary>How many of <see cref="ContentType"/>: days, PLEX, skill points or items.</summary>
    public int Quantity { get; private set; }

    /// <summary>Accelerators only: the bonus to attributes, from which their skill points are derived.</summary>
    public int? AttributeBonus { get; private set; }

    /// <summary>Accelerators only: how long the bonus lasts, before the character's skills extend it.</summary>
    public int? DurationHours { get; private set; }

    /// <summary>Any content except an accelerator, which needs <see cref="Accelerator"/>.</summary>
    public static ProductContent Of(ContentType contentType, int quantity)
    {
        if (contentType == ContentType.Accelerator)
        {
            throw new ArgumentException(
                "An accelerator needs its attribute bonus and duration.", nameof(contentType));
        }

        return new ProductContent(contentType, quantity);
    }

    public static ProductContent Accelerator(int quantity, int attributeBonus, int durationHours)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(attributeBonus);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(durationHours);

        return new ProductContent(ContentType.Accelerator, quantity, attributeBonus, durationHours);
    }

    internal ProductContent Copy() => new(ContentType, Quantity, AttributeBonus, DurationHours);
}
