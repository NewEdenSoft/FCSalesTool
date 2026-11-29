using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using FCSalesTool.Domain.Pricing;

namespace FCSalesTool.Domain.Planning;

/// <summary>
/// What a Subscription Planner question is made of: currency, accounts, months of Omega per account
/// and PLEX on hand. An instance is always within the bounds of docs/PLAN.md §5.1.
/// </summary>
public sealed record PlannerInputs
{
    public const int MinAccountCount = 1;
    public const int MaxAccountCount = 50;
    public const int MinMonths = 1;
    public const int MaxMonths = 36;
    public const int MinPlexOnHand = 0;

    /// <summary>Far above any real need; it keeps PLEX sums well inside <see cref="int"/>.</summary>
    public const int MaxPlexOnHand = 1_000_000_000;

    /// <summary>How many days of Omega one month stands for (docs/PLAN.md §5.1).</summary>
    public const int DaysPerMonth = 30;

    private PlannerInputs(Currency currency, int accountCount, int months, int plexOnHand)
    {
        Currency = currency;
        AccountCount = accountCount;
        Months = months;
        PlexOnHand = plexOnHand;
    }

    /// <summary>The built-in inputs of anyone who hasn't saved their own.</summary>
    public static PlannerInputs Default { get; } = new(Currency.USD, accountCount: 1, months: 12, plexOnHand: 0);

    public Currency Currency { get; }

    public int AccountCount { get; }

    /// <summary>Months of Omega needed per account.</summary>
    public int Months { get; }

    public int PlexOnHand { get; }

    /// <summary><see cref="Months"/> as days of Omega, still per account.</summary>
    public int RequiredDays => Months * DaysPerMonth;

    /// <summary>
    /// Checks unvalidated input. All values are required, and the numbers must be whole.
    /// On failure, <paramref name="errors"/> holds a message for every invalid value, keyed by
    /// its camel-case name (<c>currency</c>, <c>accountCount</c>, <c>months</c>, <c>plexOnHand</c>).
    /// </summary>
    public static bool TryCreate(
        string? currency,
        decimal? accountCount,
        decimal? months,
        decimal? plexOnHand,
        [NotNullWhen(true)] out PlannerInputs? inputs,
        out Dictionary<string, string[]> errors)
    {
        var problems = new Dictionary<string, string[]>();

        // Users only choose a real-money currency (ADR 0005): never PLEX, and never an enum number.
        Currency? chosen = currency switch
        {
            "EUR" => Currency.EUR,
            "USD" => Currency.USD,
            _ => null,
        };
        if (chosen is null)
        {
            problems["currency"] = ["Choose EUR or USD."];
        }

        var accounts = Whole("accountCount", accountCount, MinAccountCount, MaxAccountCount, "accounts");
        var wholeMonths = Whole("months", months, MinMonths, MaxMonths, "months");
        var plex = Whole("plexOnHand", plexOnHand, MinPlexOnHand, MaxPlexOnHand, "PLEX");

        errors = problems;
        inputs = problems.Count == 0
            ? new PlannerInputs(chosen!.Value, accounts, wholeMonths, plex)
            : null;
        return inputs is not null;

        int Whole(string name, decimal? value, int min, int max, string unit)
        {
            if (value is { } number && number >= min && number <= max && number == decimal.Truncate(number))
            {
                return (int)number;
            }

            problems[name] = [string.Create(CultureInfo.InvariantCulture, $"Enter a whole number of {unit} from {min:N0} to {max:N0}.")];
            return 0;
        }
    }
}
