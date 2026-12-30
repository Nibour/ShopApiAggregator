using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace ShopApiAggregator.Api.Auth;

/// <summary>Registers the login.</summary>
internal static class AuthRegistration
{
    /// <summary>Adds the settings, the tokens and the check of every request.</summary>
    /// <param name="services">The services to add to.</param>
    /// <returns>The same services.</returns>
    public static IServiceCollection AddJwtLogin(this IServiceCollection services)
    {
        services.AddAuthSettings();
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<SigningKeyProvider>();
        services.AddSingleton<RefreshTokenStore>();
        services.AddSingleton<TokenIssuer>();
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<AuthSettings>, SigningKeyProvider>(ConfigureTokenCheck);
        services.AddAuthorization();

        return services;
    }

    /// <summary>Adds the settings, and stops the application at startup if they are wrong.</summary>
    /// <param name="services">The services to add to.</param>
    private static void AddAuthSettings(this IServiceCollection services) =>
        services.AddOptions<AuthSettings>()
            .BindConfiguration(AuthSettings.SectionName)
            .ValidateDataAnnotations()
            .Validate<IHostEnvironment>(
                (auth, environment) => IsSafeKey(auth.SigningKey, environment),
                $"{AuthSettings.SectionName}:{nameof(AuthSettings.SigningKey)} must have at least "
                + $"{AuthSettings.MinSigningKeyBytes} bytes. Only Development works without a key.")
            .ValidateOnStart();

    /// <summary>Checks the signing key.</summary>
    /// <param name="key">The key.</param>
    /// <param name="environment">Where the application runs.</param>
    /// <returns><see langword="true"/> if it is long enough, or empty in Development.</returns>
    private static bool IsSafeKey(string key, IHostEnvironment environment) =>
        key.Length == 0
            ? environment.IsDevelopment()
            : Encoding.UTF8.GetByteCount(key) >= AuthSettings.MinSigningKeyBytes;

    /// <summary>Sets what a token must look like to be accepted.</summary>
    /// <param name="bearer">The options to change.</param>
    /// <param name="settings">The login settings.</param>
    /// <param name="signingKey">The key tokens are signed with.</param>
    /// <remarks>
    /// Tokens end exactly on time. The usual five extra minutes are for clocks of different servers, but here the same
    /// application creates and checks them.
    /// </remarks>
    private static void ConfigureTokenCheck(
        JwtBearerOptions bearer, IOptions<AuthSettings> settings, SigningKeyProvider signingKey)
    {
        bearer.MapInboundClaims = false;
        bearer.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = settings.Value.Issuer,
            ValidAudience = settings.Value.Audience,
            IssuerSigningKey = signingKey.Key,
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            ClockSkew = TimeSpan.Zero
        };
    }
}
