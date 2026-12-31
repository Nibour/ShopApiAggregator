using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;

namespace ShopApiAggregator.Application.Auth;

/// <summary>Logs users in and renews their logins.</summary>
/// <param name="refreshTokens">Remembers the refresh tokens.</param>
/// <param name="accessTokens">Creates the access tokens.</param>
/// <param name="settings">Contain the user and how long tokens can be used.</param>
/// <param name="time">The clock.</param>
public sealed class LoginService(
    IRefreshTokenStore refreshTokens,
    IAccessTokenIssuer accessTokens,
    IOptions<AuthSettings> settings,
    TimeProvider time)
{
    /// <summary>Logs a user in.</summary>
    /// <param name="username">The name of the user.</param>
    /// <param name="password">The password.</param>
    /// <param name="cancellationToken">Cancels the login.</param>
    /// <returns>The tokens, or <see langword="null"/> if the name or the password is wrong.</returns>
    /// <remarks>
    /// It always compares both, in a time that doesn't depend on how much is equal. The response time therefore doesn't
    /// tell which one was wrong.
    /// </remarks>
    public async Task<LoginTokens?> LogInAsync(
        string? username, string? password, CancellationToken cancellationToken)
    {
        var isUser = CryptographicOperations.FixedTimeEquals(Hash(username), Hash(settings.Value.Username));
        var isPassword = CryptographicOperations.FixedTimeEquals(Hash(password), Hash(settings.Value.Password));

        return isUser && isPassword ? await CreateTokensAsync(cancellationToken) : null;
    }

    /// <summary>Exchanges a refresh token for new tokens.</summary>
    /// <param name="refreshToken">The refresh token.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>
    /// The tokens, or <see langword="null"/> if the refresh token is unknown, expired or already used.
    /// </returns>
    public async Task<LoginTokens?> RefreshAsync(string? refreshToken, CancellationToken cancellationToken) =>
        await refreshTokens.TryRemoveAsync(Convert.ToHexString(Hash(refreshToken)), cancellationToken)
            ? await CreateTokensAsync(cancellationToken)
            : null;

    /// <summary>Hashes a text from the user or the settings.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The hash.</returns>
    /// <remarks>
    /// Hashes have the same length, so comparing them doesn't reveal the length of the text. A fast hash without salt
    /// is enough for refresh tokens, because a random text can't be guessed like a password.
    /// </remarks>
    private static byte[] Hash(string? text) => SHA256.HashData(Encoding.UTF8.GetBytes(text ?? string.Empty));

    /// <summary>Creates an access token and a refresh token.</summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The tokens.</returns>
    private async Task<LoginTokens> CreateTokensAsync(CancellationToken cancellationToken)
    {
        var refreshToken = RandomNumberGenerator.GetHexString(64);
        await refreshTokens.SaveAsync(
            Convert.ToHexString(Hash(refreshToken)),
            time.GetUtcNow() + settings.Value.RefreshTokenLifetime,
            cancellationToken);

        return new LoginTokens(
            accessTokens.Create(settings.Value.Username), settings.Value.TokenLifetime, refreshToken);
    }
}
