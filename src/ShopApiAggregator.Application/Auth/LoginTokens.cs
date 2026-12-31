namespace ShopApiAggregator.Application.Auth;

/// <summary>What a user gets for a login.</summary>
/// <param name="AccessToken">Gives access to the API.</param>
/// <param name="ExpiresIn">How long the access token can be used.</param>
/// <param name="RefreshToken">Can be exchanged once for new tokens.</param>
public sealed record LoginTokens(string AccessToken, TimeSpan ExpiresIn, string RefreshToken);
