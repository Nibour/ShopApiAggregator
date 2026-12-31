using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using ShopApiAggregator.Application.Settings;

namespace ShopApiAggregator.Api.Auth;

/// <summary>Registers the login.</summary>
internal static class AuthRegistration
{
    /// <summary>Adds the settings, the tokens and the check of every request.</summary>
    /// <param name="services">The services to add to.</param>
    /// <returns>The same services.</returns>
    public static IServiceCollection AddJwtLogin(this IServiceCollection services)
    {
        services.AddSettings<AuthSettings>();
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<RefreshTokenStore>();
        services.AddSingleton<TokenIssuer>();
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<AuthSettings>>(ConfigureTokenCheck);
        services.AddAuthorization();

        return services;
    }

    /// <summary>Sets what a token must look like to be accepted.</summary>
    /// <param name="bearer">The options to change.</param>
    /// <param name="settings">The login settings.</param>
    /// <remarks>
    /// Tokens end exactly on time. The usual five extra minutes are for clocks of different servers, but here the same
    /// application creates and checks them.
    /// </remarks>
    private static void ConfigureTokenCheck(JwtBearerOptions bearer, IOptions<AuthSettings> settings)
    {
        bearer.MapInboundClaims = false;
        bearer.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = settings.Value.Issuer,
            ValidAudience = settings.Value.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(settings.Value.SigningKey)),
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            ClockSkew = TimeSpan.Zero
        };
    }
}
