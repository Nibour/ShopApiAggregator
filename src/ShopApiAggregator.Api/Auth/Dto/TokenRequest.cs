namespace ShopApiAggregator.Api.Auth.Dto;

/// <summary>A login.</summary>
/// <param name="Username">The name of the user.</param>
/// <param name="Password">The password.</param>
public sealed record TokenRequest(string? Username, string? Password);
