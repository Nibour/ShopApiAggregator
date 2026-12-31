using System.Text.Json;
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
        services.AddAccessTokenCheck();
        services.AddApplication();
        services.AddInfrastructure(configuration);
        services.AddMetricsExport();

        return services;
    }

    /// <summary>Adds the OpenAPI document and the check of requests, and sets how errors and enums look.</summary>
    /// <param name="services">The services to add to.</param>
    /// <remarks>
    /// By default, only Development throws when a parameter can't be read. Doing it everywhere lets
    /// <see cref="BadRequestHandler"/> name the parameter in every environment.
    /// The naming policy gives errors the names of the parameters, such as <c>minPrice</c>.
    /// </remarks>
    private static void AddHttpDefaults(this IServiceCollection services)
    {
        services.AddOpenApi(options => options
            .AddDocumentTransformer<BearerSecurityTransformer>()
            .AddOperationTransformer<BearerSecurityTransformer>());
        services.AddValidation();
        services.AddProblemDetails();
        services.AddExceptionHandler<BadRequestHandler>();
        services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = true);
        services.ConfigureHttpJsonOptions(options =>
        {
            options.SerializerOptions.DictionaryKeyPolicy = JsonNamingPolicy.CamelCase;
            options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
        });
    }
}
