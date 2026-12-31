using System.Net;
using System.Net.Http.Headers;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Refit;
using ShopApiAggregator.Infrastructure.Http;
using ShopApiAggregator.Infrastructure.Sources;

namespace ShopApiAggregator.Infrastructure.Tests.Sources;

public class PausingSourceGatewayTests
{
    private readonly FakeTimeProvider clock = new();
    private readonly PausingSourceGateway gateway;

    public PausingSourceGatewayTests() => gateway = new PausingSourceGateway(
        new SourceGateway(), Options.Create(new HttpSettings()), clock, new FakeLogger<PausingSourceGateway>());

    [Test]
    public async Task GetAsync_NoRetryAfter_PausesForOneMinute() =>
        await AssertPauseAsync(null, TimeSpan.FromMinutes(1));

    [Test]
    [Arguments(300, 300)]
    [Arguments(3_600, 3_600)]
    [Arguments(7_200, 3_600)]
    [Arguments(0, 60)]
    public async Task GetAsync_RetryAfterSeconds_PausesThatLongUpToOneHour(int seconds, int expectedSeconds)
    {
        var retryAfter = new RetryConditionHeaderValue(TimeSpan.FromSeconds(seconds));

        await AssertPauseAsync(retryAfter, TimeSpan.FromSeconds(expectedSeconds));
    }

    [Test]
    [Arguments(120, 120)]
    [Arguments(7_200, 3_600)]
    [Arguments(0, 60)]
    [Arguments(-120, 60)]
    public async Task GetAsync_RetryAfterDate_PausesUntilThenUpToOneHour(int secondsFromNow, int expectedSeconds)
    {
        var retryAfter = new RetryConditionHeaderValue(clock.GetUtcNow().AddSeconds(secondsFromNow));

        await AssertPauseAsync(retryAfter, TimeSpan.FromSeconds(expectedSeconds));
    }

    [Test]
    public async Task GetAsync_OtherSourcePaused_StillWorks()
    {
        await FailAsync("Shop", retryAfter: null);

        await Assert.That(await SucceedAsync("Other")).IsEqualTo("value");
    }

    [Test]
    public async Task GetAsync_ShorterPauseWhilePaused_KeepsTheLongerOne()
    {
        var answer = new TaskCompletionSource<string>();
        var slowCall = gateway.GetAsync("Shop", "slow", TimeSpan.Zero, _ => answer.Task, CancellationToken.None);
        await FailAsync("Shop", new RetryConditionHeaderValue(TimeSpan.FromMinutes(5)));
        answer.SetException(new HttpRequestException("No connection"));
        await Assert.That(() => slowCall).Throws<HttpRequestException>();

        clock.Advance(TimeSpan.FromMinutes(4));

        await AssertPausedAsync("Shop");
    }

    private async Task AssertPauseAsync(RetryConditionHeaderValue? retryAfter, TimeSpan expected)
    {
        await FailAsync("Shop", retryAfter);

        clock.Advance(expected - TimeSpan.FromSeconds(1));
        await AssertPausedAsync("Shop");
        clock.Advance(TimeSpan.FromSeconds(1));
        await Assert.That(await SucceedAsync("Shop")).IsEqualTo("value");
    }

    private async Task AssertPausedAsync(string source) =>
        await Assert.That(() => SucceedAsync(source))
            .Throws<InvalidOperationException>().WithMessageContaining($"{source} is paused");

    private Task<string?> SucceedAsync(string source) =>
        gateway.GetAsync(source, "key", TimeSpan.Zero, _ => Task.FromResult("value"), CancellationToken.None);

    private async Task FailAsync(string source, RetryConditionHeaderValue? retryAfter)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "https://shop.test/");
        using var response = new HttpResponseMessage(HttpStatusCode.TooManyRequests) { RequestMessage = request };
        response.Headers.RetryAfter = retryAfter;
        var exception = await ApiException.Create(request, HttpMethod.Get, response, new RefitSettings());

        await Assert.That(() => gateway.GetAsync<string>(
            source, "key", TimeSpan.Zero, _ => throw exception, CancellationToken.None)).Throws<ApiException>();
    }
}
