using System.Buffers.Text;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using ShopApiAggregator.Api.Auth;

namespace ShopApiAggregator.Api.Tests;

public class RefreshTokenStoreTests
{
    private static readonly TimeSpan Lifetime = TimeSpan.FromDays(7);

    private readonly FakeTimeProvider clock = new();
    private readonly RefreshTokenStore store;

    public RefreshTokenStoreTests()
    {
        store = new RefreshTokenStore(Options.Create(new AuthSettings { RefreshTokenLifetime = Lifetime }), clock);
    }

    [Test]
    public async Task Replace_NewestToken_ReturnsANewOneEachTime()
    {
        var first = store.Create();
        var second = store.Replace(first);
        var third = store.Replace(second);

        await Assert.That(second).IsNotNull();
        await Assert.That(third).IsNotNull();
        await Assert.That(new[] { first, second, third }.Distinct().Count()).IsEqualTo(3);
    }

    [Test]
    public async Task Replace_UsedToken_EndsOnlyThatLogin()
    {
        var otherLogin = store.Create();
        var used = store.Create();
        var newest = store.Replace(used);

        await Assert.That(store.Replace(used)).IsNull();
        await Assert.That(store.Replace(newest)).IsNull();
        await Assert.That(store.Replace(otherLogin)).IsNotNull();
    }

    [Test]
    public async Task Replace_JustBeforeTheEnd_StartsAFullLifetimeAgain()
    {
        var first = store.Create();
        clock.Advance(Lifetime - TimeSpan.FromSeconds(1));
        var second = store.Replace(first);
        clock.Advance(Lifetime - TimeSpan.FromSeconds(1));

        await Assert.That(store.Replace(second)).IsNotNull();
    }

    [Test]
    public async Task Replace_AtTheEnd_ReturnsNull()
    {
        var token = store.Create();
        clock.Advance(Lifetime);

        await Assert.That(store.Replace(token)).IsNull();
    }

    [Test]
    [Arguments(null)]
    [Arguments("")]
    [Arguments("abc")]
    [Arguments("not a token!")]
    public async Task Replace_UnreadableToken_ReturnsNull(string? token)
    {
        await Assert.That(store.Replace(token)).IsNull();
    }

    /// <summary>A real token has 48 bytes.</summary>
    [Test]
    [Arguments(47)]
    [Arguments(48)]
    [Arguments(49)]
    [Arguments(10_000)]
    public async Task Replace_UnknownToken_ReturnsNull(int bytes)
    {
        await Assert.That(store.Replace(Base64Url.EncodeToString(new byte[bytes]))).IsNull();
    }

    [Test]
    public async Task Replace_SameTokenAtTheSameTime_WorksOnce()
    {
        var token = store.Create();

        var answers = await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => Task.Run(() => store.Replace(token))));

        await Assert.That(answers.Count(answer => answer is not null)).IsEqualTo(1);
    }
}
