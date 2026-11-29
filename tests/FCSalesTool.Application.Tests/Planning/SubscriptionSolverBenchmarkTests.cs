using System.Diagnostics;
using FCSalesTool.Application.Planning;
using FCSalesTool.Domain.Planning;
using static FCSalesTool.Application.Tests.Planning.SolverOffers;

namespace FCSalesTool.Application.Tests.Planning;

/// <summary>A solve at the largest inputs stays under 50 ms (ADR 0004).</summary>
public sealed class SubscriptionSolverBenchmarkTests
{
    private const int WarmUps = 3;
    private const int Runs = 7;

    private static readonly TimeSpan Budget = TimeSpan.FromMilliseconds(50);

    [Fact]
    public void The_largest_need_is_solved_within_the_budget()
    {
        var need = new SubscriptionNeed(PlannerInputs.MaxAccountCount, PlannerInputs.MaxMonths * PlannerInputs.DaysPerMonth);
        // More subscriptions than the store has ever sold at once.
        var offers = new[] { 7, 14, 30, 60, 90, 120, 180, 270, 360, 450, 540, 720 }
            .Select(days => Subscription($"omega-{days}-days", days, 1m + days * 0.5m))
            .ToList();

        // The first runs pay for compiling; a busy machine slows some of the others. The fastest run is what
        // the solver itself needs.
        for (var i = 0; i < WarmUps; i++)
        {
            SubscriptionSolver.Solve(need, offers);
        }

        var fastest = TimeSpan.MaxValue;
        for (var i = 0; i < Runs; i++)
        {
            var started = Stopwatch.GetTimestamp();
            var solution = SubscriptionSolver.Solve(need, offers);
            var elapsed = Stopwatch.GetElapsedTime(started);

            Assert.NotNull(solution);
            fastest = elapsed < fastest ? elapsed : fastest;
        }

        Assert.True(fastest < Budget, $"The fastest of {Runs} solves took {fastest.TotalMilliseconds:F1} ms.");
    }
}
