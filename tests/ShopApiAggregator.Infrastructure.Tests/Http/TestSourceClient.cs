using Microsoft.Extensions.DependencyInjection;
using ShopApiAggregator.Application.Statistics;
using ShopApiAggregator.Domain.Statistics;
using ShopApiAggregator.Infrastructure.Http;
using ShopApiAggregator.Infrastructure.Statistics;

namespace ShopApiAggregator.Infrastructure.Tests.Http;

/// <summary>Sends requests through everything <c>AddSourceHttpClient</c> sets up.</summary>
internal sealed class TestSourceClient : IAsyncDisposable
{
    private readonly List<(Task Sending, CancellationTokenSource Cancel)> _sent = [];
    private readonly ServiceProvider _provider;

    public TestSourceClient(
        HttpMessageHandler handler, TimeProvider clock, params (string Setting, string Value)[] settings)
    {
        var services = TestServices.Create(settings)
            .AddSingleton(clock)
            .AddRequestStatistics()
            .AddSourceHttp();
        services.AddSourceHttpClient("Shop", new Uri("https://shop.test/"))
            .ConfigurePrimaryHttpMessageHandler(() => handler);
        _provider = services.BuildServiceProvider();
    }

    public ApiStatistics Statistics => _provider.GetRequiredService<IStatisticsStore>().Read().Single();

    /// <summary>Sends a request the way Refit does: it returns as soon as the headers have arrived.</summary>
    public async Task<HttpResponseMessage> SendAsync(CancellationToken cancellationToken = default)
    {
        var cancel = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var sending = _provider.GetRequiredService<IHttpClientFactory>()
            .CreateClient("Shop")
            .GetAsync(new Uri("search", UriKind.Relative), HttpCompletionOption.ResponseHeadersRead, cancel.Token);
        _sent.Add((sending, cancel));

        return await sending.WaitAsync(TestGuard.Limit, CancellationToken.None);
    }

    /// <summary>Cancels what a failed test left unfinished, then cleans up.</summary>
    /// <remarks>The clean-up waits for unfinished requests, which never end while the test's clock stands still.</remarks>
    public async ValueTask DisposeAsync()
    {
        foreach (var (sending, cancel) in _sent)
        {
            await cancel.CancelAsync();
            await sending.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            cancel.Dispose();
        }

        await _provider.DisposeAsync();
    }
}
