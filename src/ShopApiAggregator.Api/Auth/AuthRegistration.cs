using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using ShopApiAggregator.Application;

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
            .ValidateText(nameof(AuthSettings.Issuer), auth => auth.Issuer)
            .ValidateText(nameof(AuthSettings.Audience), auth => auth.Audience)
            .ValidateText(nameof(AuthSettings.Username), auth => auth.Username)
            .ValidateText(nameof(AuthSettings.Password), auth => auth.Password)
            .ValidatePositive(
                $"{AuthSettings.SectionName}:{nameof(AuthSettings.TokenLifetime)}", auth => auth.TokenLifetime)
            .Validate<IHostEnvironment>(
                (auth, environment) => IsSafeKey(auth.SigningKey, environment),
                $"{AuthSettings.SectionName}:{nameof(AuthSettings.SigningKey)} must have at least "
                + $"{AuthSettings.MinSigningKeyBytes} bytes. Only Development works without a key.")
            .ValidateOnStart();

    /// <summary>Requires a setting to contain text.</summary>
    /// <param name="builder">The settings to check.</param>
    /// <param name="name">The name of the setting.</param>
    /// <param name="read">Reads the setting.</param>
    /// <returns>The same builder.</returns>
    private static OptionsBuilder<AuthSettings> ValidateText(
        this OptionsBuilder<AuthSettings> builder, string name, Func<AuthSettings, string> read) =>
        builder.Validate(
            auth => !string.IsNullOrWhiteSpace(read(auth)), $"{AuthSettings.SectionName}:{name} must not be empty.");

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
