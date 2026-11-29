namespace FCSalesTool.Api.Planning;

/// <summary>The planners' settings, from the configuration section <c>Planner</c>.</summary>
public sealed class PlannerOptions
{
    public const string Section = "Planner";

    /// <summary>
    /// How many months back the last sale of an event tag may have started to get a row in the comparison.
    /// </summary>
    public int LookbackMonths { get; set; } = 24;
}
