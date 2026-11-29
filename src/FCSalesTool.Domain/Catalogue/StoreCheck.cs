namespace FCSalesTool.Domain.Catalogue;

/// <summary>An admin's confirmation that every price recorded for a store was correct at a given time.</summary>
public sealed class StoreCheck
{
    // For EF Core, which fills the properties itself.
    private StoreCheck()
    {
    }

    public StoreCheck(Store store, DateTimeOffset checkedAt, Guid? checkedBy = null)
    {
        Store = store;
        CheckedAt = checkedAt.ToUniversalTime();
        CheckedBy = checkedBy;
    }

    public Guid Id { get; private set; } = Guid.NewGuid();

    public Store Store { get; private set; }

    /// <summary>When the prices were confirmed, in UTC.</summary>
    public DateTimeOffset CheckedAt { get; private set; }

    /// <summary>The account that confirmed them; <c>null</c> when unknown, as for a backfilled check.</summary>
    public Guid? CheckedBy { get; private set; }
}
