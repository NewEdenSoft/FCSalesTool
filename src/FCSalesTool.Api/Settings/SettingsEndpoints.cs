using System.Security.Claims;
using FCSalesTool.Api.Planning;
using FCSalesTool.Domain.Planning;
using FCSalesTool.Infrastructure.Identity;
using FCSalesTool.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace FCSalesTool.Api.Settings;

/// <summary>The signed-in user's saved planner inputs.</summary>
public static class SettingsEndpoints
{
    public static void MapSettingsEndpoints(this RouteGroupBuilder api)
    {
        var settings = api.MapGroup("/me/settings").WithTags("Settings").RequireAuthorization();
        settings.MapGet("/", GetSettings).WithName("GetSettings");
        settings.MapPut("/", UpdateSettings).WithName("UpdateSettings");
    }

    private static async Task<Results<Ok<UserSettingsResponse>, UnauthorizedHttpResult>> GetSettings(
        ClaimsPrincipal principal, UserManager<AppUser> users, AppDbContext db, CancellationToken ct)
    {
        var user = await users.GetUserAsync(principal);
        if (user is null)
        {
            return TypedResults.Unauthorized();
        }

        var saved = await db.UserSettings.AsNoTracking().SingleOrDefaultAsync(s => s.UserId == user.Id, ct);
        return TypedResults.Ok(saved is null
            ? UserSettingsResponse.From(PlannerInputs.Default)
            : UserSettingsResponse.From(saved));
    }

    /// <summary>Replaces the saved settings; every value is required.</summary>
    private static async Task<Results<Ok<UserSettingsResponse>, ValidationProblem, UnauthorizedHttpResult>> UpdateSettings(
        PlannerInputsRequest request, ClaimsPrincipal principal, UserManager<AppUser> users, AppDbContext db, CancellationToken ct)
    {
        var user = await users.GetUserAsync(principal);
        if (user is null)
        {
            return TypedResults.Unauthorized();
        }

        if (!request.TryValidate(out var inputs, out var problem))
        {
            return problem;
        }

        var saved = await db.UserSettings.SingleOrDefaultAsync(s => s.UserId == user.Id, ct);
        if (saved is null)
        {
            saved = new UserSettings(user.Id, inputs);
            db.UserSettings.Add(saved);
        }
        else
        {
            saved.Save(inputs);
        }

        await db.SaveChangesAsync(ct);
        return TypedResults.Ok(UserSettingsResponse.From(saved));
    }
}
