using System.Threading.Channels;

namespace ShopApiAggregator.Infrastructure.Tests;

/// <summary>Answers HTTP requests without a network, and remembers them.</summary>
internal sealed class FakeHttpHandler(Func<HttpRequestMessage, HttpResponseMessage> answer) : HttpMessageHandler
{
    private readonly Channel<HttpRequestMessage> _arrivals = Channel.CreateUnbounded<HttpRequestMessage>();

    public List<HttpRequestMessage> Requests { get; } = [];

    /// <summary>Completes when the next request arrives, or at once if one is already waiting to be noticed.</summary>
    public async Task WaitForRequestAsync() => await _arrivals.Reader.ReadAsync().AsTask().WaitAsync(TestGuard.Limit);

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Requests.Add(request);
        _arrivals.Writer.TryWrite(request);

        var response = answer(request);
        response.RequestMessage = request;

        return Task.FromResult(response);
    }
}
