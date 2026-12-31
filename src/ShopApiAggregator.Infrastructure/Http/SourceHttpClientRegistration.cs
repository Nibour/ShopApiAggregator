using System.Net;
using System.Threading.RateLimiting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;
using Polly;
using ShopApiAggregator.Application.Settings;

namespace ShopApiAggregator.Infrastructure.Http;

/// <summary>Registers what the HTTP clients of all sources share.</summary>
internal static class SourceHttpClientRegistration
{
    /// <summary>Adds the settings and the handlers that <see cref="AddSourceHandlers"/> uses.</summary>
    /// <param name="services">The services to add to.</param>
    /// <returns>The same services.</returns>
    public static IServiceCollection AddSourceHttp(this IServiceCollection services)
    {
        services.AddSettings<HttpSettings>();
        services.AddTransient<CallerTokenHandler>();
        services.AddTransient<StatisticsHandler>();
        services.AddTransient<BufferingHandler>();

        return services;
    }

    /// <summary>Gives the HTTP client of a source its user agent, timeouts, retry, limit and statistics.</summary>
    /// <param name="client">The client.</param>
    /// <param name="configuration">The settings, from which the timeouts and the retry are read.</param>
    /// <returns>The same client.</returns>
    /// <remarks>
    /// The handlers run in the order they are added. The limit and the statistics come after the retry, so that they
    /// count each attempt. The pipelines are selected by authority, so that each shop has a limit of its own, although
    /// shops of the same system share a client. <c>429 Too Many Requests</c> is not retried, because asking again would
    /// only make it worse. None of this belongs in the client defaults, which would also limit the export of telemetry.
    /// </remarks>
    public static IHttpClientBuilder AddSourceHandlers(this IHttpClientBuilder client, IConfiguration configuration)
    {
        client.ConfigureHttpClient(http => http.DefaultRequestHeaders.UserAgent.ParseAdd("ShopApiAggregator"));

        client.AddHttpMessageHandler<CallerTokenHandler>();
        client.AddStandardResilienceHandler(configuration.GetSection("Http:Resilience"))
            .Configure(options => options.Retry.ShouldHandle = attempt => ValueTask.FromResult(
                attempt.Outcome.Result?.StatusCode != HttpStatusCode.TooManyRequests
                && HttpClientResiliencePredicates.IsTransient(attempt.Outcome)))
            .SelectPipelineByAuthority();
        client.AddResilienceHandler("limit", (pipeline, context) =>
            {
                var limiter = new SlidingWindowRateLimiter(new SlidingWindowRateLimiterOptions
                {
                    PermitLimit = context.GetOptions<HttpSettings>().RequestsPerMinute,
                    Window = TimeSpan.FromMinutes(1),
                    SegmentsPerWindow = 60
                });

                context.OnPipelineDisposed(limiter.Dispose);
                pipeline.AddRateLimiter(limiter);
            })
            .SelectPipelineByAuthority();
        client.AddHttpMessageHandler<StatisticsHandler>();
        client.AddHttpMessageHandler<BufferingHandler>();

        return client;
    }
}
