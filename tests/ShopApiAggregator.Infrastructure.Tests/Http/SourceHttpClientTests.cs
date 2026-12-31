using System.Net;
using Polly.RateLimiting;
using Polly.Timeout;

namespace ShopApiAggregator.Infrastructure.Tests.Http;

public class SourceHttpClientTests
{
    private readonly TestClock clock = new();

    [Test]
    public async Task Send_Ok_RecordsOneRequest()
    {
        using var handler = new FakeHttpHandler(_ => new HttpResponseMessage(HttpStatusCode.OK));
        await using var client = new TestSourceClient(handler, clock);

        using var response = await client.SendAsync();

        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(handler.Requests.Single().RequestUri).IsEqualTo(new Uri("https://shop.test/search"));
        await Assert.That(handler.Requests.Single().Headers.UserAgent.ToString()).IsEqualTo("ShopApiAggregator");
        await AssertRecordedAsync(client, total: 1, failed: 0);
    }

    [Test]
    [Arguments(HttpStatusCode.BadGateway)]
    [Arguments(HttpStatusCode.RequestTimeout)]
    public async Task Send_TemporaryErrorThenOk_RetriesOnce(HttpStatusCode error)
    {
        using var handler = AnswerWith(error, HttpStatusCode.OK);
        await using var client = new TestSourceClient(handler, clock);

        var sending = client.SendAsync();
        await clock.SkipRetryDelayAsync();
        using var response = await sending;

        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(handler.Requests.Count).IsEqualTo(2);
        await AssertRecordedAsync(client, total: 2, failed: 1);
    }

    [Test]
    public async Task Send_ServerErrorTwice_StopsAfterOneRetry()
    {
        using var handler = AnswerWith(HttpStatusCode.BadGateway, HttpStatusCode.BadGateway, HttpStatusCode.OK);
        await using var client = new TestSourceClient(handler, clock);

        var sending = client.SendAsync();
        await clock.SkipRetryDelayAsync();
        using var response = await sending;

        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.BadGateway);
        await Assert.That(handler.Requests.Count).IsEqualTo(2);
        await AssertRecordedAsync(client, total: 2, failed: 2);
    }

    [Test]
    public async Task Send_ServerErrorWithRetryAfter_StillUsesTheShortDelay()
    {
        var answers = new Queue<HttpResponseMessage>([
            new HttpResponseMessage(HttpStatusCode.ServiceUnavailable) { Headers = { { "Retry-After", "300" } } },
            new HttpResponseMessage(HttpStatusCode.OK)
        ]);
        using var handler = new FakeHttpHandler(_ => answers.Dequeue());
        await using var client = new TestSourceClient(handler, clock);

        var sending = client.SendAsync();
        var delay = await clock.SkipRetryDelayAsync();
        using var response = await sending;

        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(delay).IsBetween(TimeSpan.FromMilliseconds(375), TimeSpan.FromMilliseconds(625));
    }

    [Test]
    public async Task Send_ConnectionFails_RetriesOnce()
    {
        using var handler = new FakeHttpHandler(_ => throw new HttpRequestException("No connection"));
        await using var client = new TestSourceClient(handler, clock);

        var sending = client.SendAsync();
        await clock.SkipRetryDelayAsync();

        await Assert.That(() => sending).Throws<HttpRequestException>();
        await AssertRecordedAsync(client, total: 2, failed: 2);
    }

    [Test]
    [Arguments(HttpStatusCode.TooManyRequests)]
    [Arguments(HttpStatusCode.NotFound)]
    public async Task Send_ClientError_IsNotRetried(HttpStatusCode status)
    {
        using var handler = AnswerWith(status, HttpStatusCode.OK);
        await using var client = new TestSourceClient(handler, clock);

        using var response = await client.SendAsync();

        await Assert.That(response.StatusCode).IsEqualTo(status);
        await Assert.That(handler.Requests.Count).IsEqualTo(1);
        await AssertRecordedAsync(client, total: 1, failed: 1);
    }

    [Test]
    public async Task Send_BodyStalls_TimesOutAndCountsFailures()
    {
        using var handler = AnswerWithStalledBody();
        await using var client = new TestSourceClient(handler, clock);

        var sending = client.SendAsync();
        await handler.WaitForRequestAsync();
        clock.Advance(TimeSpan.FromSeconds(5));
        await clock.SkipRetryDelayAsync();
        await handler.WaitForRequestAsync();
        clock.Advance(TimeSpan.FromSeconds(5));

        await Assert.That(() => sending).Throws<TimeoutRejectedException>();
        await AssertRecordedAsync(client, total: 2, failed: 2);
        await Assert.That((await client.GetStatisticsAsync()).AverageResponseTimeMs).IsEqualTo(5_000);
    }

    [Test]
    public async Task Send_TotalTimePasses_StopsDuringTheRetry()
    {
        using var handler = AnswerWithStalledBody();
        await using var client = new TestSourceClient(
            handler, clock, ("Http:Resilience:TotalRequestTimeout:Timeout", "00:00:07"));

        var sending = client.SendAsync();
        await handler.WaitForRequestAsync();
        clock.Advance(TimeSpan.FromSeconds(5));
        var delay = await clock.SkipRetryDelayAsync();
        await handler.WaitForRequestAsync();
        clock.Advance(TimeSpan.FromSeconds(2) - delay);

        await Assert.That(() => sending).Throws<TimeoutRejectedException>();
        await AssertRecordedAsync(client, total: 2, failed: 2);
    }

    [Test]
    public async Task Send_CallerLeaves_RecordsNothing()
    {
        using var handler = AnswerWithStalledBody();
        await using var client = new TestSourceClient(handler, clock);
        using var caller = new CancellationTokenSource();

        var sending = client.SendAsync(cancellationToken: caller.Token);
        await handler.WaitForRequestAsync();
        await caller.CancelAsync();

        await Assert.That(() => sending).Throws<OperationCanceledException>();
        await Assert.That(handler.Requests.Count).IsEqualTo(1);
        await AssertRecordedAsync(client, total: 0, failed: 0);
    }

    [Test]
    public async Task Send_LimitReached_ThrowsWithoutRequestOrRecord()
    {
        using var handler = new FakeHttpHandler(_ => new HttpResponseMessage(HttpStatusCode.OK));
        await using var client = new TestSourceClient(handler, clock, ("Http:RequestsPerMinute", "1"));
        using var first = await client.SendAsync();

        await Assert.That(() => client.SendAsync()).Throws<RateLimiterRejectedException>();

        await Assert.That(handler.Requests.Count).IsEqualTo(1);
        await AssertRecordedAsync(client, total: 1, failed: 0);
    }

    [Test]
    public async Task Send_LimitReachedForOneShop_OtherShopStillWorks()
    {
        using var handler = AnswerWith(HttpStatusCode.OK, HttpStatusCode.OK);
        await using var client = new TestSourceClient(handler, clock, ("Http:RequestsPerMinute", "1"));
        using var first = await client.SendAsync("https://shop.test/search");

        await Assert.That(() => client.SendAsync("https://shop.test/search")).Throws<RateLimiterRejectedException>();
        using var other = await client.SendAsync("https://other.test/search");

        await Assert.That(other.StatusCode).IsEqualTo(HttpStatusCode.OK);
    }

    [Test]
    public async Task Send_RetryWouldPassTheLimit_IsNotSent()
    {
        using var handler = AnswerWith(HttpStatusCode.BadGateway, HttpStatusCode.OK);
        await using var client = new TestSourceClient(handler, clock, ("Http:RequestsPerMinute", "1"));

        var sending = client.SendAsync();
        await clock.SkipRetryDelayAsync();

        await Assert.That(() => sending).Throws<RateLimiterRejectedException>();
        await Assert.That(handler.Requests.Count).IsEqualTo(1);
        await AssertRecordedAsync(client, total: 1, failed: 1);
    }

    private static FakeHttpHandler AnswerWith(params HttpStatusCode[] statuses)
    {
        var remaining = new Queue<HttpStatusCode>(statuses);

        return new FakeHttpHandler(_ => new HttpResponseMessage(remaining.Dequeue()));
    }

    private static FakeHttpHandler AnswerWithStalledBody() =>
        new(_ => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StalledContent() });

    private static async Task AssertRecordedAsync(TestSourceClient client, int total, int failed)
    {
        var statistics = await client.GetStatisticsAsync();

        await Assert.That(statistics.TotalRequests).IsEqualTo(total);
        await Assert.That(statistics.FailedRequests).IsEqualTo(failed);
    }
}
