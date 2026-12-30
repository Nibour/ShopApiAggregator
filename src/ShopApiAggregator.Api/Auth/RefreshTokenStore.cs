using System.Buffers;
using System.Buffers.Text;
using System.Security.Cryptography;
using Microsoft.Extensions.Options;

namespace ShopApiAggregator.Api.Auth;

/// <summary>Creates refresh tokens and remembers the newest one of each login.</summary>
/// <param name="settings">The login settings.</param>
/// <param name="time">Tells the time.</param>
/// <remarks>
/// A token consists of the random id of its login and a random secret. The id stays the same when a token is replaced,
/// so a used token is recognised without keeping it. The logins are kept in memory and are lost on restart.
/// </remarks>
internal sealed class RefreshTokenStore(IOptions<AuthSettings> settings, TimeProvider time)
{
    /// <summary>The number of bytes that identify the login.</summary>
    private const int IdLength = 16;

    /// <summary>The number of bytes in a token: the id and a secret of 32 bytes.</summary>
    private const int TokenLength = IdLength + 32;

    /// <summary>Protects the logins, so that a token can't be used twice at the same time.</summary>
    private readonly Lock access = new();

    /// <summary>The logins that can still be renewed, by their id.</summary>
    private readonly Dictionary<Guid, Login> logins = [];

    /// <summary>Creates the first token of a new login.</summary>
    /// <returns>The token.</returns>
    public string Create()
    {
        lock (access)
        {
            RemoveExpired();

            return AddToken(Guid.NewGuid());
        }
    }

    /// <summary>Exchanges a token for a new one.</summary>
    /// <param name="token">The token.</param>
    /// <returns>The new token, or <see langword="null"/> if the given one is unknown, expired or already used.</returns>
    /// <remarks>
    /// A used token ends its login, because either the user or a thief is holding a copy, and there is no way to tell
    /// which of them is asking.
    /// </remarks>
    public string? Replace(string? token)
    {
        var bytes = new byte[TokenLength];

        if (!TryRead(token, bytes))
        {
            return null;
        }

        var id = GetId(bytes);

        lock (access)
        {
            RemoveExpired();

            return logins.Remove(id, out var login) && CryptographicOperations.FixedTimeEquals(login.Hash, Hash(bytes))
                ? AddToken(id)
                : null;
        }
    }

    /// <summary>Reads a token.</summary>
    /// <param name="token">The token.</param>
    /// <param name="bytes">Receives its bytes.</param>
    /// <returns><see langword="true"/> if it has the right form.</returns>
    private static bool TryRead(string? token, Span<byte> bytes) =>
        Base64Url.DecodeFromChars(token, bytes, out _, out var written) == OperationStatus.Done
        && written == TokenLength;

    /// <summary>Gets the id of the login from a token.</summary>
    /// <param name="token">The bytes of the token.</param>
    /// <returns>The id.</returns>
    private static Guid GetId(ReadOnlySpan<byte> token) => new(token[..IdLength]);

    /// <summary>Hashes a token, so that the memory never contains one that works.</summary>
    /// <param name="token">The bytes of the token.</param>
    /// <returns>The hash.</returns>
    /// <remarks>A fast hash without salt is enough, because a random secret can't be guessed like a password.</remarks>
    private static byte[] Hash(ReadOnlySpan<byte> token) => SHA256.HashData(token);

    /// <summary>Creates a token and remembers it as the newest one of its login.</summary>
    /// <param name="id">The id of the login.</param>
    /// <returns>The token.</returns>
    private string AddToken(Guid id)
    {
        byte[] token = [.. id.ToByteArray(), .. RandomNumberGenerator.GetBytes(TokenLength - IdLength)];
        logins.Add(id, new Login(Hash(token), time.GetUtcNow() + settings.Value.RefreshTokenLifetime));

        return Base64Url.EncodeToString(token);
    }

    /// <summary>Forgets the logins whose newest token has expired.</summary>
    private void RemoveExpired()
    {
        var now = time.GetUtcNow();

        foreach (var (id, login) in logins)
        {
            if (login.Expires <= now)
            {
                logins.Remove(id);
            }
        }
    }

    /// <summary>A login that can still be renewed.</summary>
    /// <param name="Hash">The hash of its newest token.</param>
    /// <param name="Expires">When that token expires.</param>
    private sealed record Login(byte[] Hash, DateTimeOffset Expires);
}
