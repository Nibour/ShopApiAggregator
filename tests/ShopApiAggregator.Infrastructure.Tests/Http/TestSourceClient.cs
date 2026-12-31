using Microsoft.Extensions.DependencyInjection;
using ShopApiAggregator.Application;
using ShopApiAggregator.Application.Statistics;
using ShopApiAggregator.Domain.Statistics;
using ShopApiAggregator.Infrastructure.Http;
using ShopApiAggregator.Infrastructure.Statistics;

namespace ShopApiAggregator.Infrastructure.Tests.Http;

/// <summary>Sends requests of the source "Shop" through everything <c>AddSourceHandlers</c> sets up.</summary>
internal sealed class TestSourceClient : IAsyncDisposable
{
    private readonly List<(Task Sending, CancellationTokenSource Cancel)> sent = [];
    private readonly ServiceProvider provider;

    public TestSourceClient(
        HttpMessageHandler handler, TimeProvider clock, params (string Setting, string Value)[] settings)
    {
        var configuration = TestSettings.Read(settings);
        provider = new ServiceCollection()
            .AddSingleton(configuration)
            .AddSingleton(clock)
            .AddApplication()
            .AddRequestStatistics()
            .AddSourceHttp()
            .AddHttpClient("Shop")
            .AddSourceHandlers(configuration)
            .ConfigurePrimaryHttpMessageHandler(() => handler)
            .Services.BuildServiceProvider();
    }

    /// <summary>Reads what was recorded. It is empty if no request was.</summary>
    public async Task<ApiStatistics> GetStatisticsAsync() =>
        (await provider.GetRequiredService<IStatisticsStore>().GetAllAsync(CancellationToken.None))
        .SingleOrDefault(new ApiStatistics("Shop"));

    /// <summary>Sends a request the way Refit does: it returns as soon as the headers have arrived.</summary>
    public async Task<HttpResponseMessage> SendAsync(
        string address = "https://shop.test/search", CancellationToken cancellationToken = default)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, address);
        request.Options.Set(new HttpRequestOptionsKey<string>(StatisticsHandler.Source), "Shop");
        var cancel = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var sending = provider.GetRequiredService<IHttpClientFactory>()
            .CreateClient("Shop")
            .SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancel.Token);
        sent.Add((sending, cancel));

        return await sending.WaitAsync(TestGuard.Limit, CancellationToken.None);
    }

    /// <summary>Cancels what a failed test left unfinished, then cleans up.</summary>
    /// <remarks>The clean-up waits for unfinished requests, which never end while the test's clock stands still.</remarks>
    public async ValueTask DisposeAsync()
    {
        foreach (var (sending, cancel) in sent)
        {
            await cancel.CancelAsync();
            await sending.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            cancel.Dispose();
        }

        await provider.DisposeAsync();
    }
}
