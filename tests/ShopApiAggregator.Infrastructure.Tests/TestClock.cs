using System.Threading.Channels;
using Microsoft.Extensions.Time.Testing;

namespace ShopApiAggregator.Infrastructure.Tests;

/// <summary>A clock that only moves when told to, and that tells when somebody starts waiting for it.</summary>
internal sealed class TestClock : FakeTimeProvider
{
    private readonly Channel<TimeSpan> timers = Channel.CreateUnbounded<TimeSpan>();

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        var timer = base.CreateTimer(callback, state, dueTime, period);
        timers.Writer.TryWrite(dueTime);

        return timer;
    }

    /// <summary>Waits until somebody starts waiting for this clock.</summary>
    /// <returns>How long they want to wait.</returns>
    public async Task<TimeSpan> WaitForTimerAsync() =>
        await timers.Reader.ReadAsync().AsTask().WaitAsync(TestGuard.Limit);

    /// <summary>Waits until the delay before a retry has started, then skips it.</summary>
    /// <remarks>The delay is the only timer shorter than a second.</remarks>
    public async Task<TimeSpan> SkipRetryDelayAsync()
    {
        TimeSpan delay;

        do
        {
            delay = await WaitForTimerAsync();
        }
        while (delay <= TimeSpan.Zero || delay >= TimeSpan.FromSeconds(1));

        Advance(delay);

        return delay;
    }
}
