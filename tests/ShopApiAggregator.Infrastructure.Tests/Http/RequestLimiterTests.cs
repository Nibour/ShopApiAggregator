using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using ShopApiAggregator.Infrastructure.Http;

namespace ShopApiAggregator.Infrastructure.Tests.Http;

public class RequestLimiterTests
{
    private readonly FakeTimeProvider _clock = new();

    [Test]
    public async Task TryTake_LimitReached_RefusesUntilAMinutePasses()
    {
        var limiter = CreateLimiter();

        await Assert.That(TakeMany(limiter, 30)).IsEqualTo(30);
        await Assert.That(limiter.TryTake("Shop")).IsFalse();
        await Assert.That(limiter.TryTake("Other")).IsTrue();

        _clock.Advance(TimeSpan.FromSeconds(59));
        await Assert.That(limiter.TryTake("Shop")).IsFalse();

        _clock.Advance(TimeSpan.FromSeconds(1));
        await Assert.That(limiter.TryTake("Shop")).IsTrue();
    }

    [Test]
    public async Task TryTake_RequestsSpreadOut_FreesOnlyThoseOlderThanAMinute()
    {
        var limiter = CreateLimiter();
        TakeMany(limiter, 10);
        _clock.Advance(TimeSpan.FromSeconds(40));
        TakeMany(limiter, 20);

        _clock.Advance(TimeSpan.FromSeconds(20));

        await Assert.That(TakeMany(limiter, 30)).IsEqualTo(10);
    }

    [Test]
    public async Task TryTake_ManyThreads_NeverExceedsTheLimit()
    {
        var limiter = CreateLimiter();

        var taken = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => Task.Run(() => TakeMany(limiter, 1_000))));

        await Assert.That(taken.Sum()).IsEqualTo(30);
    }

    private static int TakeMany(RequestLimiter limiter, int attempts) =>
        Enumerable.Range(0, attempts).Count(_ => limiter.TryTake("Shop"));

    private RequestLimiter CreateLimiter() => new(Options.Create(new HttpSettings { RequestsPerMinute = 30 }), _clock);
}
