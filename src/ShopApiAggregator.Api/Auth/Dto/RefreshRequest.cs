namespace ShopApiAggregator.Api.Auth.Dto;

/// <summary>Asks for a new access token without logging in again.</summary>
/// <param name="RefreshToken">The newest refresh token of the login.</param>
public sealed record RefreshRequest(string? RefreshToken);
