using Microsoft.Extensions.Options;
using NSubstitute;
using ShopApiAggregator.Application.Statistics;
using ShopApiAggregator.Domain.Statistics;
using ShopApiAggregator.Infrastructure.Http;

namespace ShopApiAggregator.Infrastructure.Tests.Http;

public class StatisticsHandlerTests
{
    /// <summary>A store in memory ignores the token, but a database would save nothing with a cancelled one.</summary>
    [Test]
    public async Task SendAsync_RequestTimedOut_RecordsWithoutTheCancelledToken()
    {
        var store = Substitute.For<IStatisticsStore>();
        var recorder = new StatisticsRecorder(
            store,
            Options.Create(new StatisticsSettings()),
            Options.Create(new AnomalySettings()),
            TimeProvider.System);
        using var shop = new FakeHttpHandler(_ => throw new OperationCanceledException());
        using var client = new HttpMessageInvoker(
            new StatisticsHandler(recorder, TimeProvider.System) { InnerHandler = shop });
        using var request = new HttpRequestMessage(HttpMethod.Get, "https://shop.test/");
        request.Options.Set(new HttpRequestOptionsKey<string>(StatisticsHandler.Source), "Shop");
        using var timeout = new CancellationTokenSource();
        await timeout.CancelAsync();

        await Assert.That(() => client.SendAsync(request, timeout.Token)).Throws<OperationCanceledException>();

        await store.Received(1).UpdateAsync(
            "Shop",
            Arg.Any<Func<ApiStatistics, ApiStatistics>>(),
            Arg.Is<CancellationToken>(token => !token.IsCancellationRequested));
    }
}
