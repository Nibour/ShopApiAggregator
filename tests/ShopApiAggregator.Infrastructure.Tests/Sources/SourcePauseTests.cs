using System.Net.Http.Headers;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using ShopApiAggregator.Infrastructure.Http;
using ShopApiAggregator.Infrastructure.Sources;

namespace ShopApiAggregator.Infrastructure.Tests.Sources;

public class SourcePauseTests
{
    private static readonly TimeSpan OneSecond = TimeSpan.FromSeconds(1);

    private readonly FakeTimeProvider _clock = new();

    [Test]
    public async Task IsPaused_NeverPaused_ReturnsFalse()
    {
        await Assert.That(CreatePause().IsPaused("Shop")).IsFalse();
    }

    [Test]
    public async Task Pause_NoHeader_LastsOneMinute() => await AssertLastsAsync(null, TimeSpan.FromMinutes(1));

    [Test]
    [Arguments(300, 300)]
    [Arguments(3_600, 3_600)]
    [Arguments(7_200, 3_600)]
    [Arguments(0, 60)]
    public async Task Pause_SecondsGiven_LastsThatLongUpToOneHour(int seconds, int expectedSeconds)
    {
        var retryAfter = new RetryConditionHeaderValue(TimeSpan.FromSeconds(seconds));

        await AssertLastsAsync(retryAfter, TimeSpan.FromSeconds(expectedSeconds));
    }

    [Test]
    [Arguments(120, 120)]
    [Arguments(7_200, 3_600)]
    [Arguments(0, 60)]
    [Arguments(-120, 60)]
    public async Task Pause_DateGiven_LastsUntilThenUpToOneHour(int secondsFromNow, int expectedSeconds)
    {
        var retryAfter = new RetryConditionHeaderValue(_clock.GetUtcNow().AddSeconds(secondsFromNow));

        await AssertLastsAsync(retryAfter, TimeSpan.FromSeconds(expectedSeconds));
    }

    [Test]
    public async Task Pause_OneSource_LeavesOthersAlone()
    {
        var pause = CreatePause();

        pause.Pause("Shop", retryAfter: null);

        await Assert.That(pause.IsPaused("Other")).IsFalse();
    }

    [Test]
    public async Task Pause_ShorterThanTheCurrentOne_KeepsTheLongerOne()
    {
        var pause = CreatePause();
        pause.Pause("Shop", new RetryConditionHeaderValue(TimeSpan.FromMinutes(5)));

        pause.Pause("Shop", retryAfter: null);

        _clock.Advance(TimeSpan.FromMinutes(4));
        await Assert.That(pause.IsPaused("Shop")).IsTrue();
    }

    private async Task AssertLastsAsync(RetryConditionHeaderValue? retryAfter, TimeSpan expected)
    {
        var pause = CreatePause();

        var length = pause.Pause("Shop", retryAfter);

        await Assert.That(length).IsEqualTo(expected);
        _clock.Advance(expected - OneSecond);
        await Assert.That(pause.IsPaused("Shop")).IsTrue();
        _clock.Advance(OneSecond);
        await Assert.That(pause.IsPaused("Shop")).IsFalse();
    }

    private SourcePause CreatePause() => new(Options.Create(new HttpSettings()), _clock);
}
