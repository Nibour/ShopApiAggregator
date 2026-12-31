namespace ShopApiAggregator.Application.Auth;

/// <summary>Remembers the refresh tokens that can still be used.</summary>
/// <remarks>It only gets hashes, so nobody who reads the store finds a token that works.</remarks>
public interface IRefreshTokenStore
{
    /// <summary>Saves a token.</summary>
    /// <param name="tokenHash">The hash of the token.</param>
    /// <param name="expiresAt">When the token expires.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A task that ends when the token is saved.</returns>
    Task SaveAsync(string tokenHash, DateTimeOffset expiresAt, CancellationToken cancellationToken);

    /// <summary>Removes a token, so that it can't be used again.</summary>
    /// <param name="tokenHash">The hash of the token.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns><see langword="true"/> if the token was there and hadn't expired.</returns>
    /// <remarks>If the same token is removed twice at the same moment, only one of the calls may succeed.</remarks>
    Task<bool> TryRemoveAsync(string tokenHash, CancellationToken cancellationToken);
}
