using Microsoft.AspNetCore.Http.HttpResults;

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

        group.MapPost("/token", CreateToken)
            .WithName("CreateToken")
            .WithSummary("Returns the tokens for a username and password.")
            .WithDescription("Send the access token to the other endpoints in the header Authorization: Bearer.");
        group.MapPost("/refresh", RefreshToken)
            .WithName("RefreshToken")
            .WithSummary("Exchanges a refresh token for new tokens.")
            .WithDescription(
                "Each refresh token works once. Using one again ends the login, and the user has to log in again.");
    }

    /// <summary>Creates the tokens for a login.</summary>
    /// <param name="request">The login.</param>
    /// <param name="issuer">Checks the login.</param>
    /// <returns>The tokens, or <c>401</c> if the login is wrong.</returns>
    private static Results<Ok<TokenResponse>, ProblemHttpResult> CreateToken(TokenRequest request, TokenIssuer issuer) =>
        Answer(issuer.Issue(request), "The username or password is wrong.");

    /// <summary>Creates new tokens for a login that already exists.</summary>
    /// <param name="request">Contains the refresh token.</param>
    /// <param name="issuer">Checks the refresh token.</param>
    /// <returns>The tokens, or <c>401</c> if the refresh token can't be used.</returns>
    private static Results<Ok<TokenResponse>, ProblemHttpResult> RefreshToken(
        RefreshRequest request, TokenIssuer issuer) =>
        Answer(issuer.Renew(request), "The refresh token is unknown, expired or already used. Please log in again.");

    /// <summary>Turns the result into an answer.</summary>
    /// <param name="tokens">The tokens, if there are any.</param>
    /// <param name="problem">What was wrong if there are none.</param>
    /// <returns>The tokens or <c>401</c>.</returns>
    private static Results<Ok<TokenResponse>, ProblemHttpResult> Answer(TokenResponse? tokens, string problem) =>
        tokens is null
            ? TypedResults.Problem(problem, statusCode: StatusCodes.Status401Unauthorized)
            : TypedResults.Ok(tokens);
}
