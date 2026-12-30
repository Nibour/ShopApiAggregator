using System.Text.Json.Serialization;
using ShopApiAggregator.Api.Auth;
using ShopApiAggregator.Api.Telemetry;
using ShopApiAggregator.Application;
using ShopApiAggregator.Infrastructure;

namespace ShopApiAggregator.Api;

/// <summary>Registers everything the application needs.</summary>
internal static class ConfigureServices
{
    /// <summary>Adds the services of all projects.</summary>
    /// <param name="services">The services to add to.</param>
    /// <param name="configuration">The settings.</param>
    /// <returns>The same services.</returns>
    public static IServiceCollection AddApiServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddHttpDefaults();
        services.AddJwtLogin();
        services.AddApplication();
        services.AddInfrastructure(configuration);
        services.AddMetricsExport(configuration);

        return services;
    }

    /// <summary>Adds the OpenAPI document, and sets how errors and enums look in the answers.</summary>
    /// <param name="services">The services to add to.</param>
    /// <remarks>
    /// Development normally throws when a parameter can't be read. Turning that off gives the same <c>400</c> answer in
    /// every environment.
    /// </remarks>
    private static void AddHttpDefaults(this IServiceCollection services)
    {
        services.AddOpenApi(options => options
            .AddDocumentTransformer<BearerSecurityTransformer>()
            .AddOperationTransformer<BearerSecurityTransformer>());
        services.AddProblemDetails();
        services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = false);
        services.ConfigureHttpJsonOptions(options =>
            options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
    }
}
