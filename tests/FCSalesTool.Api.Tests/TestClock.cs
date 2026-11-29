namespace FCSalesTool.Api.Tests;

/// <summary>The system clock, until a test fixes "now".</summary>
public sealed class TestClock : TimeProvider
{
    public DateTimeOffset? FixedNow { get; set; }

    public override DateTimeOffset GetUtcNow() => FixedNow?.ToUniversalTime() ?? base.GetUtcNow();
}
