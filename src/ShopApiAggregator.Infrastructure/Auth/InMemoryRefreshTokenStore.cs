using System.Collections.Concurrent;
using ShopApiAggregator.Application.Auth;

namespace ShopApiAggregator.Infrastructure.Auth;

/// <summary>Keeps the refresh tokens in memory until the application stops.</summary>
/// <param name="time">The clock.</param>
internal sealed class InMemoryRefreshTokenStore(TimeProvider time) : IRefreshTokenStore
{
    /// <summary>When each token expires, by its hash.</summary>
    private readonly ConcurrentDictionary<string, DateTimeOffset> tokens = new();

    /// <inheritdoc/>
    /// <remarks>It also forgets the expired tokens, so the memory used doesn't keep growing.</remarks>
    public Task SaveAsync(string tokenHash, DateTimeOffset expiresAt, CancellationToken cancellationToken)
    {
        foreach (var expired in tokens.Where(token => token.Value <= time.GetUtcNow()))
        {
            tokens.TryRemove(expired);
        }

        tokens[tokenHash] = expiresAt;

        return Task.CompletedTask;
    }

    /// <inheritdoc/>
    public Task<bool> TryRemoveAsync(string tokenHash, CancellationToken cancellationToken) =>
        Task.FromResult(tokens.TryRemove(tokenHash, out var expiresAt) && expiresAt > time.GetUtcNow());
}
