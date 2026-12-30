using System.ComponentModel.DataAnnotations;
using ShopApiAggregator.Application.Settings;

namespace ShopApiAggregator.Api.Auth;

/// <summary>Who can log in, and what the tokens contain.</summary>
public sealed record AuthSettings
{
    /// <summary>The section these settings are read from.</summary>
    public const string SectionName = "Auth";

    /// <summary>The shortest signing key, in bytes, that is safe for the algorithm the tokens use.</summary>
    public const int MinSigningKeyBytes = 32;

    /// <summary>Gets the application that hands out the tokens.</summary>
    [Required]
    public string Issuer { get; init; } = "ShopApiAggregator";

    /// <summary>Gets the application the tokens are for.</summary>
    [Required]
    public string Audience { get; init; } = "ShopApiAggregator";

    /// <summary>Gets how long an access token can be used.</summary>
    [Positive]
    public TimeSpan TokenLifetime { get; init; } = TimeSpan.FromMinutes(15);

    /// <summary>Gets how long a refresh token can be exchanged for new tokens.</summary>
    [Positive]
    public TimeSpan RefreshTokenLifetime { get; init; } = TimeSpan.FromDays(7);

    /// <summary>Gets the name of the only user.</summary>
    [Required]
    public string Username { get; init; } = string.Empty;

    /// <summary>Gets the password of the only user.</summary>
    [Required]
    public string Password { get; init; } = string.Empty;

    /// <summary>Gets the secret text that tokens are signed with. It can only be empty in Development.</summary>
    public string SigningKey { get; init; } = string.Empty;
}
