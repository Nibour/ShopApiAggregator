namespace ShopApiAggregator.Api.Auth;

/// <summary>A token that gives access to the other endpoints.</summary>
/// <param name="AccessToken">The token, to be sent as <c>Authorization: Bearer</c>.</param>
/// <param name="TokenType">The kind of token, always <c>Bearer</c>.</param>
/// <param name="ExpiresIn">How long the token can be used, in seconds.</param>
public sealed record TokenResponse(string AccessToken, string TokenType, int ExpiresIn);
