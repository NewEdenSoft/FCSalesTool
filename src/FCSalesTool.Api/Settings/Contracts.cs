using FCSalesTool.Domain.Planning;

namespace FCSalesTool.Api.Settings;

/// <param name="Currency">The currency code, "EUR" or "USD".</param>
public sealed record UserSettingsResponse(string Currency, int AccountCount, int Months, int PlexOnHand)
{
    internal static UserSettingsResponse From(PlannerInputs inputs) =>
        new(inputs.Currency.ToString(), inputs.AccountCount, inputs.Months, inputs.PlexOnHand);

    internal static UserSettingsResponse From(UserSettings saved) =>
        new(saved.Currency.ToString(), saved.AccountCount, saved.Months, saved.PlexOnHand);
}
