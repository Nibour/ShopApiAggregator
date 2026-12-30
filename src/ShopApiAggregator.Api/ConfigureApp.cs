using Microsoft.AspNetCore.Authentication.JwtBearer;
using Scalar.AspNetCore;
using ShopApiAggregator.Api.Auth;
using ShopApiAggregator.Api.Currencies;
using ShopApiAggregator.Api.Offers;
using ShopApiAggregator.Api.Shops;
using ShopApiAggregator.Api.Statistics;

namespace ShopApiAggregator.Api;

/// <summary>Maps everything the application answers to.</summary>
internal static class ConfigureApp
{
    /// <summary>Maps all endpoints under <c>/api/v1</c>.</summary>
    /// <param name="app">The routes to add them to.</param>
    /// <returns>The same routes.</returns>
    /// <remarks>Every endpoint needs a token, unless it allows anonymous users itself.</remarks>
    public static IEndpointRouteBuilder MapApiEndpoints(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api/v1")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        api.MapAuthEndpoints();
        api.MapOfferEndpoints();
        api.MapShopEndpoints();
        api.MapCurrencyEndpoints();
        api.MapStatisticsEndpoints();

        return app;
    }

    /// <summary>Maps the OpenAPI document and the Scalar page that shows it. Neither needs a token.</summary>
    /// <param name="app">The routes to add them to.</param>
    /// <returns>The same routes.</returns>
    public static IEndpointRouteBuilder MapApiDocumentation(this IEndpointRouteBuilder app)
    {
        app.MapOpenApi().AllowAnonymous();
        app.MapScalarApiReference(options => options
                .WithTitle("ShopApiAggregator")
                .AddPreferredSecuritySchemes(JwtBearerDefaults.AuthenticationScheme)
                .DisableAgent()
                .DisableMcp()
                .DisableTelemetry()
                .HideDeveloperTools()
                .HideClientButton())
            .AllowAnonymous();

        return app;
    }
}
