namespace FCSalesTool.Domain.Sales;

/// <summary>A recurring occasion that sales are grouped by, such as Black Friday or the Anniversary.</summary>
public sealed class EventTag
{
    public const int NameMaxLength = 64;

    // For EF Core, which fills the properties itself.
    private EventTag() => Name = null!;

    public EventTag(string name, int? typicalMonth = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        name = name.Trim();
        if (name.Length > NameMaxLength)
        {
            throw new ArgumentException($"A name has at most {NameMaxLength} characters.", nameof(name));
        }

        if (typicalMonth is { } month)
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(month, 1, nameof(typicalMonth));
            ArgumentOutOfRangeException.ThrowIfGreaterThan(month, 12, nameof(typicalMonth));
        }

        Name = name;
        TypicalMonth = typicalMonth;
    }

    public Guid Id { get; private set; } = Guid.NewGuid();

    public string Name { get; private set; }

    /// <summary>The month the occasion usually falls in, from 1 to 12; <c>null</c> when it has none.</summary>
    public int? TypicalMonth { get; private set; }
}
