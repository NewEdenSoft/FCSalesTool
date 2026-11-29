using System.Diagnostics.CodeAnalysis;
using FCSalesTool.Domain.Planning;
using Microsoft.AspNetCore.Http.HttpResults;

namespace FCSalesTool.Api.Planning;

/// <summary>
/// Planner inputs as a client sends them, not yet checked. Everything is nullable, and the numbers
/// are decimal, so a missing or fractional value gets a field error instead of an unreadable body.
/// </summary>
/// <param name="Currency">"EUR" or "USD".</param>
public sealed record PlannerInputsRequest(string? Currency, decimal? AccountCount, decimal? Months, decimal? PlexOnHand)
{
    /// <summary>The validated inputs, or the validation <c>ProblemDetails</c> to answer with.</summary>
    internal bool TryValidate(
        [NotNullWhen(true)] out PlannerInputs? inputs,
        [NotNullWhen(false)] out ValidationProblem? problem)
    {
        var valid = PlannerInputs.TryCreate(Currency, AccountCount, Months, PlexOnHand, out inputs, out var errors);
        problem = valid ? null : TypedResults.ValidationProblem(errors);
        return valid;
    }
}
