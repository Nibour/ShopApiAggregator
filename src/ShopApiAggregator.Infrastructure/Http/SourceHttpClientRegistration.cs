using System.Net;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Options;
using Polly;
using Polly.Timeout;
using ShopApiAggregator.Application;
using ShopApiAggregator.Application.Statistics;

namespace ShopApiAggregator.Infrastructure.Http;

/// <summary>Registers the HTTP clients that call the sources.</summary>
internal static class SourceHttpClientRegistration
{
    /// <summary>How we introduce ourselves to the sources.</summary>
    private const string UserAgent = "ShopApiAggregator";

    /// <summary>Adds what all sources share: the settings and the request limiter.</summary>
    /// <param name="services">The services to add to.</param>
    /// <returns>The same services.</returns>
    public static IServiceCollection AddSourceHttp(this IServiceCollection services)
    {
        services.AddOptions<HttpSettings>()
            .BindConfiguration(HttpSettings.SectionName)
            .ValidatePositive(NameOf(nameof(HttpSettings.AttemptTimeout)), http => http.AttemptTimeout)
            .ValidatePositive(NameOf(nameof(HttpSettings.TotalTimeout)), http => http.TotalTimeout)
            .ValidatePositive(NameOf(nameof(HttpSettings.RetryDelay)), http => http.RetryDelay)
            .ValidatePositive(NameOf(nameof(HttpSettings.RequestsPerMinute)), http => http.RequestsPerMinute)
            .ValidatePositive(NameOf(nameof(HttpSettings.DefaultPause)), http => http.DefaultPause)
            .ValidatePositive(NameOf(nameof(HttpSettings.MaxPause)), http => http.MaxPause)
            .Validate(
                http => http.AttemptTimeout <= http.TotalTimeout,
                $"{NameOf(nameof(HttpSettings.AttemptTimeout))} must not be longer than {NameOf(nameof(HttpSettings.TotalTimeout))}.")
            .ValidateOnStart();
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<RequestLimiter>();

        return services;
    }

    /// <summary>Adds the HTTP client for one source.</summary>
    /// <param name="services">The services to add to.</param>
    /// <param name="source">The name of the source, which is also the name of the client.</param>
    /// <param name="address">The address of the source.</param>
    /// <returns>A builder to configure the client further.</returns>
    public static IHttpClientBuilder AddSourceHttpClient(
        this IServiceCollection services, string source, Uri address) =>
        services.AddSourceHttpClient(source, _ => address);

    /// <summary>Adds the HTTP client for one source, whose address is known only once the application runs.</summary>
    /// <param name="services">The services to add to.</param>
    /// <param name="source">The name of the source, which is also the name of the client.</param>
    /// <param name="getAddress">Gets the address of the source, for example from options.</param>
    /// <returns>A builder to configure the client further.</returns>
    /// <remarks>
    /// The handlers run in the order they are added. The limit and the statistics come after the retry, so that they
    /// count each attempt. The timeouts are part of the retry step, so the client's own timeout is switched off.
    /// </remarks>
    public static IHttpClientBuilder AddSourceHttpClient(
        this IServiceCollection services, string source, Func<IServiceProvider, Uri> getAddress)
    {
        services.AddSingleton(new SourceName(source));

        var client = services.AddHttpClient(source, (provider, http) =>
        {
            http.BaseAddress = getAddress(provider);
            http.Timeout = Timeout.InfiniteTimeSpan;
            http.DefaultRequestHeaders.UserAgent.ParseAdd(UserAgent);
        });

        client.AddHttpMessageHandler(() => new CallerTokenHandler());
        client.AddResilienceHandler("source", ConfigureResilience);
        client.AddHttpMessageHandler(provider =>
            new RequestLimitHandler(source, provider.GetRequiredService<RequestLimiter>()));
        client.AddHttpMessageHandler(provider => new StatisticsHandler(
            source, provider.GetRequiredService<IStatisticsStore>(), provider.GetRequiredService<TimeProvider>()));

        return client;
    }

    /// <summary>Sets up the timeouts and the retry.</summary>
    /// <param name="pipeline">The pipeline to set up.</param>
    /// <param name="context">Gives access to the services.</param>
    /// <remarks>
    /// A <c>Retry-After</c> header is ignored here, because waiting for it could use up the whole time. Pausing the
    /// source takes care of it.
    /// </remarks>
    private static void ConfigureResilience(
        ResiliencePipelineBuilder<HttpResponseMessage> pipeline, ResilienceHandlerContext context)
    {
        var settings = context.ServiceProvider.GetRequiredService<IOptions<HttpSettings>>().Value;

        pipeline.TimeProvider = context.ServiceProvider.GetRequiredService<TimeProvider>();
        pipeline
            .AddTimeout(settings.TotalTimeout)
            .AddRetry(new HttpRetryStrategyOptions
            {
                MaxRetryAttempts = 1,
                Delay = settings.RetryDelay,
                BackoffType = DelayBackoffType.Constant,
                UseJitter = true,
                ShouldRetryAfterHeader = false,
                ShouldHandle = attempt => ValueTask.FromResult(IsTransient(attempt.Outcome))
            })
            .AddTimeout(settings.AttemptTimeout);
    }

    /// <summary>Checks whether a second attempt may succeed.</summary>
    /// <param name="outcome">How the first attempt ended.</param>
    /// <returns><see langword="true"/> for connection errors, timeouts and server errors.</returns>
    /// <remarks><c>429 Too Many Requests</c> is not among them: asking again would only make it worse.</remarks>
    private static bool IsTransient(Outcome<HttpResponseMessage> outcome) =>
        outcome.Exception is HttpRequestException or TimeoutRejectedException
        || outcome.Result?.StatusCode >= HttpStatusCode.InternalServerError;

    /// <summary>Gets the full name of a setting, as it appears in the configuration.</summary>
    /// <param name="setting">The name within the section.</param>
    /// <returns>The full name.</returns>
    private static string NameOf(string setting) => $"{HttpSettings.SectionName}:{setting}";
}
