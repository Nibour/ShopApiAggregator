using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using ShopApiAggregator.Application.Auth;

namespace ShopApiAggregator.Infrastructure.Auth;

/// <summary>Creates access tokens as JWTs.</summary>
/// <param name="settings">Contain the key and what the tokens contain.</param>
/// <param name="time">The clock.</param>
internal sealed class JwtIssuer(IOptions<AuthSettings> settings, TimeProvider time) : IAccessTokenIssuer
{
    /// <inheritdoc/>
    public string Create(string username)
    {
        var now = time.GetUtcNow().UtcDateTime;
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(settings.Value.SigningKey));

        return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = settings.Value.Issuer,
            Audience = settings.Value.Audience,
            Claims = new Dictionary<string, object> { [JwtRegisteredClaimNames.Sub] = username },
            IssuedAt = now,
            NotBefore = now,
            Expires = now + settings.Value.TokenLifetime,
            SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256)
        });
    }
}
