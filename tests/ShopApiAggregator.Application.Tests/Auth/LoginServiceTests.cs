using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using ShopApiAggregator.Application.Auth;

namespace ShopApiAggregator.Application.Tests.Auth;

public class LoginServiceTests
{
    private static readonly AuthSettings Settings = new()
    {
        Username = "demo",
        Password = "secret",
        TokenLifetime = TimeSpan.FromMinutes(15),
        RefreshTokenLifetime = TimeSpan.FromDays(7)
    };

    private readonly IRefreshTokenStore store = Substitute.For<IRefreshTokenStore>();
    private readonly IAccessTokenIssuer issuer = Substitute.For<IAccessTokenIssuer>();
    private readonly FakeTimeProvider clock = new();
    private readonly LoginService service;

    public LoginServiceTests()
    {
        issuer.Create("demo").Returns("access token");
        service = new LoginService(store, issuer, Options.Create(Settings), clock);
    }

    [Test]
    public async Task LogInAsync_CorrectLogin_ReturnsTokensAndSavesOnlyTheHash()
    {
        var tokens = await service.LogInAsync("demo", "secret", CancellationToken.None);

        await Assert.That(tokens?.AccessToken).IsEqualTo("access token");
        await Assert.That(tokens?.ExpiresIn).IsEqualTo(TimeSpan.FromMinutes(15));
        await Assert.That(tokens?.RefreshToken.Length).IsEqualTo(64);
        await store.Received(1).SaveAsync(
            Hash(tokens?.RefreshToken), clock.GetUtcNow() + TimeSpan.FromDays(7), Arg.Any<CancellationToken>());
    }

    [Test]
    [Arguments("demo", "wrong")]
    [Arguments("wrong", "secret")]
    [Arguments("demo", "SECRET")]
    [Arguments("", "")]
    [Arguments(null, null)]
    public async Task LogInAsync_WrongLogin_ReturnsNullAndSavesNothing(string? username, string? password)
    {
        await Assert.That(await service.LogInAsync(username, password, CancellationToken.None)).IsNull();
        await Assert.That(store.ReceivedCalls()).IsEmpty();
    }

    [Test]
    public async Task RefreshAsync_KnownToken_ReplacesIt()
    {
        store.TryRemoveAsync(Hash("known"), Arg.Any<CancellationToken>()).Returns(true);

        var tokens = await service.RefreshAsync("known", CancellationToken.None);

        await Assert.That(tokens?.AccessToken).IsEqualTo("access token");
        await Assert.That(tokens?.RefreshToken).IsNotEqualTo("known");
        await store.Received(1).SaveAsync(
            Hash(tokens?.RefreshToken), clock.GetUtcNow() + TimeSpan.FromDays(7), Arg.Any<CancellationToken>());
    }

    [Test]
    [Arguments(null)]
    [Arguments("")]
    [Arguments("unknown")]
    public async Task RefreshAsync_UnknownToken_ReturnsNullAndSavesNothing(string? token)
    {
        await Assert.That(await service.RefreshAsync(token, CancellationToken.None)).IsNull();
        await store.DidNotReceive().SaveAsync(
            Arg.Any<string>(), Arg.Any<DateTimeOffset>(), Arg.Any<CancellationToken>());
    }

    private static string Hash(string? token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token ?? string.Empty)));
}
