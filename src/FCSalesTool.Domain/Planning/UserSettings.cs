using FCSalesTool.Domain.Pricing;

namespace FCSalesTool.Domain.Planning;

/// <summary>
/// The planner inputs a user saved as their own. A user who never saved has none and gets
/// <see cref="PlannerInputs.Default"/>.
/// </summary>
public sealed class UserSettings
{
    public UserSettings(Guid userId, PlannerInputs inputs)
    {
        UserId = userId;
        Save(inputs);
    }

    /// <summary>For EF Core.</summary>
    private UserSettings()
    {
    }

    public Guid UserId { get; private set; }

    public Currency Currency { get; private set; }

    public int AccountCount { get; private set; }

    public int Months { get; private set; }

    public int PlexOnHand { get; private set; }

    /// <summary>Replaces the saved inputs.</summary>
    public void Save(PlannerInputs inputs)
    {
        Currency = inputs.Currency;
        AccountCount = inputs.AccountCount;
        Months = inputs.Months;
        PlexOnHand = inputs.PlexOnHand;
    }
}
