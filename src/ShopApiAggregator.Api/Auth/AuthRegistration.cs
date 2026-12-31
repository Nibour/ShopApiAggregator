using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using ShopApiAggregator.Application.Auth;

namespace ShopApiAggregator.Api.Auth;

/// <summary>Registers the check of access tokens.</summary>
internal static class AuthRegistration
{
    /// <summary>Adds the check of the access token that every request needs.</summary>
    /// <param name="services">The services to add to.</param>
    /// <returns>The same services.</returns>
    public static IServiceCollection AddAccessTokenCheck(this IServiceCollection services)
    {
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
