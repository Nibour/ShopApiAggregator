using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace ShopApiAggregator.Api.Auth;

/// <summary>Checks logins and creates tokens.</summary>
/// <param name="settings">The login settings.</param>
/// <param name="signingKey">The key to sign tokens with.</param>
/// <param name="time">Tells the time.</param>
internal sealed class TokenIssuer(IOptions<AuthSettings> settings, SigningKeyProvider signingKey, TimeProvider time)
{
    /// <summary>Creates a token for a login.</summary>
    /// <param name="request">The login.</param>
    /// <returns>The token, or <see langword="null"/> if the login is wrong.</returns>
    public TokenResponse? Issue(TokenRequest request) =>
        IsCorrect(request)
            ? new TokenResponse(
                CreateToken(), JwtBearerDefaults.AuthenticationScheme, (int)settings.Value.TokenLifetime.TotalSeconds)
            : null;

    /// <summary>Compares two texts in a time that doesn't depend on how much of them is equal.</summary>
    /// <param name="given">The text from the user.</param>
    /// <param name="expected">The correct text.</param>
    /// <returns><see langword="true"/> if they are equal.</returns>
    /// <remarks>Comparing hashes hides the length of the correct text too.</remarks>
    private static bool AreEqual(string? given, string expected) => CryptographicOperations.FixedTimeEquals(
        SHA256.HashData(Encoding.UTF8.GetBytes(given ?? string.Empty)),
        SHA256.HashData(Encoding.UTF8.GetBytes(expected)));

    /// <summary>Checks a login.</summary>
    /// <param name="request">The login.</param>
    /// <returns><see langword="true"/> if the name and the password are correct.</returns>
    /// <remarks>It always compares both, so the response time doesn't tell which one was wrong.</remarks>
    private bool IsCorrect(TokenRequest request) =>
        AreEqual(request.Username, settings.Value.Username) & AreEqual(request.Password, settings.Value.Password);

    /// <summary>Creates a signed token for the user.</summary>
    /// <returns>The token.</returns>
    private string CreateToken()
    {
        var now = time.GetUtcNow().UtcDateTime;

        return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = settings.Value.Issuer,
            Audience = settings.Value.Audience,
            Claims = new Dictionary<string, object> { [JwtRegisteredClaimNames.Sub] = settings.Value.Username },
            IssuedAt = now,
            NotBefore = now,
            Expires = now + settings.Value.TokenLifetime,
            SigningCredentials = new SigningCredentials(signingKey.Key, SecurityAlgorithms.HmacSha256)
        });
    }
}
