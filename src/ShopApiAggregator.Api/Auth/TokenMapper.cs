using Riok.Mapperly.Abstractions;
using ShopApiAggregator.Api.Auth.Dto;
using ShopApiAggregator.Application.Auth;

namespace ShopApiAggregator.Api.Auth;

/// <summary>Maps the tokens to the answer. Mapperly writes the code at build time.</summary>
[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
internal static partial class TokenMapper
{
    /// <summary>Turns the tokens into the answer.</summary>
    /// <param name="tokens">The tokens.</param>
    /// <returns>The answer.</returns>
    [MapValue(nameof(TokenResponse.TokenType), "Bearer")]
    public static partial TokenResponse ToResponse(this LoginTokens tokens);

    /// <summary>Turns a time into seconds, as clients expect it.</summary>
    /// <param name="time">The time.</param>
    /// <returns>The seconds.</returns>
    private static int ToSeconds(TimeSpan time) => (int)time.TotalSeconds;
}
