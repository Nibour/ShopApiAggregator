namespace ShopApiAggregator.Api.Auth.Dto;

/// <summary>The tokens of a login.</summary>
/// <param name="AccessToken">Gives access to the other endpoints, sent as <c>Authorization: Bearer</c>.</param>
/// <param name="TokenType">The kind of access token, always <c>Bearer</c>.</param>
/// <param name="ExpiresIn">How long the access token can be used, in seconds.</param>
/// <param name="RefreshToken">Can be exchanged once for new tokens.</param>
public sealed record TokenResponse(string AccessToken, string TokenType, int ExpiresIn, string RefreshToken);
