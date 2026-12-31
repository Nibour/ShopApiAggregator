using Microsoft.Extensions.Time.Testing;
using ShopApiAggregator.Infrastructure.Auth;

namespace ShopApiAggregator.Infrastructure.Tests.Auth;

public class InMemoryRefreshTokenStoreTests
{
    private static readonly TimeSpan Lifetime = TimeSpan.FromDays(7);

    private readonly FakeTimeProvider clock = new();
    private readonly InMemoryRefreshTokenStore store;

    public InMemoryRefreshTokenStoreTests()
    {
        store = new InMemoryRefreshTokenStore(clock);
    }

    [Test]
    public async Task TryRemoveAsync_SavedToken_WorksOnceAndLeavesOthers()
    {
        await SaveAsync("first");
        await SaveAsync("second");

        await Assert.That(await TryRemoveAsync("first")).IsTrue();
        await Assert.That(await TryRemoveAsync("first")).IsFalse();
        await Assert.That(await TryRemoveAsync("second")).IsTrue();
    }

    [Test]
    public async Task TryRemoveAsync_UnknownToken_ReturnsFalse()
    {
        await Assert.That(await TryRemoveAsync("unknown")).IsFalse();
    }

    [Test]
    [Arguments(-1, true)]
    [Arguments(0, false)]
    public async Task TryRemoveAsync_AroundTheEnd_WorksOnlyBefore(int secondsAfterTheEnd, bool expected)
    {
        await SaveAsync("token");
        clock.Advance(Lifetime + TimeSpan.FromSeconds(secondsAfterTheEnd));

        await Assert.That(await TryRemoveAsync("token")).IsEqualTo(expected);
    }

    /// <summary>The barrier makes all users try the same token at the same moment, one token after the other.</summary>
    [Test]
    public async Task TryRemoveAsync_AtTheSameTime_WorksOnce()
    {
        const int users = 4;
        var tokens = Enumerable.Range(0, 1000).Select(number => $"token {number}").ToList();
        foreach (var token in tokens)
        {
            await SaveAsync(token);
        }

        using var barrier = new Barrier(users);
        var removed = await Task.WhenAll(Enumerable.Range(0, users).Select(_ => Task.Run(async () =>
        {
            var count = 0;
            foreach (var token in tokens)
            {
                barrier.SignalAndWait();
                count += await TryRemoveAsync(token) ? 1 : 0;
            }

            return count;
        })));

        await Assert.That(removed.Sum()).IsEqualTo(tokens.Count);
    }

    /// <summary>The clock goes back at the end, because an expired token is refused in any case.</summary>
    [Test]
    public async Task SaveAsync_OtherTokenExpired_ForgetsIt()
    {
        await SaveAsync("expired");
        var start = clock.GetUtcNow();
        clock.Advance(Lifetime);

        await SaveAsync("new");
        clock.AdjustTime(start);

        await Assert.That(await TryRemoveAsync("expired")).IsFalse();
        await Assert.That(await TryRemoveAsync("new")).IsTrue();
    }

    private Task SaveAsync(string tokenHash) =>
        store.SaveAsync(tokenHash, clock.GetUtcNow() + Lifetime, CancellationToken.None);

    private Task<bool> TryRemoveAsync(string tokenHash) => store.TryRemoveAsync(tokenHash, CancellationToken.None);
}
