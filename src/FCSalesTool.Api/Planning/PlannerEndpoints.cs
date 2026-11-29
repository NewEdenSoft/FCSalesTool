using FCSalesTool.Application.Planning;
using FCSalesTool.Domain.Planning;
using FCSalesTool.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace FCSalesTool.Api.Planning;

/// <summary>The planners. Open to anonymous visitors.</summary>
public static class PlannerEndpoints
{
    public static void MapPlannerEndpoints(this RouteGroupBuilder api)
    {
        var planner = api.MapGroup("/planner").WithTags("Planner");
        planner.MapPost("/subscription", PlanSubscription)
            .WithName("PlanSubscription")
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);
    }

    /// <summary>What covering the accounts for the months costs. Every input is required.</summary>
    private static async Task<Results<Ok<SubscriptionPlanResponse>, ValidationProblem, ProblemHttpResult>> PlanSubscription(
        PlannerInputsRequest request,
        AppDbContext db,
        TimeProvider clock,
        IOptions<PlannerOptions> options,
        CancellationToken ct)
    {
        if (!request.TryValidate(out var inputs, out var problem))
        {
            return problem;
        }

        var now = clock.GetUtcNow();
        var lookbackMonths = options.Value.LookbackMonths;
        var since = SubscriptionPlanner.LookbackStart(now, lookbackMonths);

        // The whole catalogue: it is small, and the offer service decides what has an offer.
        var products = await db.Products.AsNoTracking().AsSplitQuery().ToListAsync(ct);

        // The sales running now, however long ago they started, and those started within the lookback.
        var sales = await db.Sales.AsNoTracking().AsSplitQuery()
            .Where(s => s.StartsAt <= now && (s.StartsAt >= since || s.EndsAt == null || now < s.EndsAt))
            .ToListAsync(ct);
        var eventTags = await db.EventTags.AsNoTracking().ToListAsync(ct);

        if (SubscriptionPlanner.Compare(inputs, products, sales, eventTags, now, lookbackMonths) is not { } comparison)
        {
            return NeedNotCovered(inputs);
        }

        var latestChecks = await db.StoreChecks.LatestPerStoreAsync(ct);
        return TypedResults.Ok(SubscriptionPlanResponse.From(comparison, latestChecks));
    }

    private static ProblemHttpResult NeedNotCovered(PlannerInputs inputs) => TypedResults.Problem(
        title: "These accounts can't be covered at today's prices.",
        detail: $"No Omega subscription has a price in {inputs.Currency} today.",
        statusCode: StatusCodes.Status422UnprocessableEntity,
        extensions: new Dictionary<string, object?> { ["code"] = "need_not_covered" });
}
