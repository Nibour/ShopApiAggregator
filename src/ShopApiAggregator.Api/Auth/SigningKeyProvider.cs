using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace ShopApiAggregator.Api.Auth;

/// <summary>Holds the key that tokens are signed and checked with.</summary>
/// <param name="settings">The login settings.</param>
/// <remarks>
/// Without a configured key it creates a random one, so tokens stop working after a restart. The settings are checked
/// before they get here, and only Development allows an empty key.
/// </remarks>
internal sealed class SigningKeyProvider(IOptions<AuthSettings> settings)
{
    /// <summary>Gets the key.</summary>
    public SymmetricSecurityKey Key { get; } = new(settings.Value.SigningKey is { Length: > 0 } key
        ? Encoding.UTF8.GetBytes(key)
        : RandomNumberGenerator.GetBytes(AuthSettings.MinSigningKeyBytes));
}
