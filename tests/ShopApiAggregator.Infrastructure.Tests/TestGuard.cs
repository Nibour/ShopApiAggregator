namespace ShopApiAggregator.Infrastructure.Tests;

internal static class TestGuard
{
    /// <summary>Stops a broken test from hanging. A passing test never waits for it.</summary>
    public static readonly TimeSpan Limit = TimeSpan.FromSeconds(5);
}
