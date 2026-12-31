using Microsoft.AspNetCore.Http.HttpResults;
using ShopApiAggregator.Api.Auth.Dto;
using ShopApiAggregator.Application.Auth;

namespace ShopApiAggregator.Api.Auth;

/// <summary>The endpoints that hand out tokens.</summary>
internal static class AuthEndpoints
{
    /// <summary>Maps the endpoints, which are the only ones that need no access token.</summary>
    /// <param name="routes">The routes to add them to.</param>
    public static void MapAuthEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/auth")
            .WithTags("Auth")
            .AllowAnonymous()
            .ProducesProblem(StatusCodes.Status400BadRequest);

        group.MapPost("/token", CreateTokenAsync)
            .WithName("CreateToken")
            .WithSummary("Returns the tokens for a username and password.")
            .WithDescription("Send the access token to the other endpoints in the header Authorization: Bearer.");
        group.MapPost("/refresh", RefreshTokenAsync)
            .WithName("RefreshToken")
            .WithSummary("Exchanges a refresh token for new tokens.")
            .WithDescription("Each refresh token works once. The answer contains the next one.");
    }

    /// <summary>Creates the tokens for a login.</summary>
    /// <param name="request">The login.</param>
    /// <param name="logins">Checks the login.</param>
    /// <param name="cancellationToken">Cancelled when the user leaves.</param>
    /// <returns>The tokens, or <c>401</c> if the login is wrong.</returns>
    private static async Task<Results<Ok<TokenResponse>, ProblemHttpResult>> CreateTokenAsync(
        TokenRequest request, LoginService logins, CancellationToken cancellationToken) =>
        Answer(
            await logins.LogInAsync(request.Username, request.Password, cancellationToken),
            "The username or password is wrong.");

    /// <summary>Exchanges a refresh token for new tokens.</summary>
    /// <param name="request">Contains the refresh token.</param>
    /// <param name="logins">Checks the refresh token.</param>
    /// <param name="cancellationToken">Cancelled when the user leaves.</param>
    /// <returns>The tokens, or <c>401</c> if the refresh token can't be used.</returns>
    private static async Task<Results<Ok<TokenResponse>, ProblemHttpResult>> RefreshTokenAsync(
        RefreshRequest request, LoginService logins, CancellationToken cancellationToken) =>
        Answer(
            await logins.RefreshAsync(request.RefreshToken, cancellationToken),
            "The refresh token is unknown, expired or already used. Please log in again.");

    /// <summary>Turns the result into an answer.</summary>
    /// <param name="tokens">The tokens, if there are any.</param>
    /// <param name="problem">What was wrong if there are none.</param>
    /// <returns>The tokens or <c>401</c>.</returns>
    private static Results<Ok<TokenResponse>, ProblemHttpResult> Answer(LoginTokens? tokens, string problem) =>
        tokens is null
            ? TypedResults.Problem(problem, statusCode: StatusCodes.Status401Unauthorized)
            : TypedResults.Ok(tokens.ToResponse());
}
