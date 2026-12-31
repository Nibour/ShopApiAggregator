using Microsoft.Extensions.DependencyInjection;
using ShopApiAggregator.Application.Auth;

namespace ShopApiAggregator.Infrastructure.Auth;

/// <summary>Registers how tokens are created and where they are kept.</summary>
internal static class TokenRegistration
{
    /// <summary>Adds the creation of access tokens and the store for refresh tokens.</summary>
    /// <param name="services">The services to add to.</param>
    /// <returns>The same services.</returns>
    public static IServiceCollection AddTokens(this IServiceCollection services)
    {
        services.AddSingleton<IRefreshTokenStore, InMemoryRefreshTokenStore>();
        services.AddTransient<IAccessTokenIssuer, JwtIssuer>();

        return services;
    }
}
