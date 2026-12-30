using Microsoft.AspNetCore.Http.HttpResults;

namespace ShopApiAggregator.Api.Auth;

/// <summary>The endpoint that hands out tokens.</summary>
internal static class AuthEndpoints
{
    /// <summary>Maps the endpoint, which is the only one that needs no token.</summary>
    /// <param name="routes">The routes to add it to.</param>
    public static void MapAuthEndpoints(this IEndpointRouteBuilder routes) =>
        routes.MapGroup("/auth")
            .WithTags("Auth")
            .AllowAnonymous()
            .MapPost("/token", CreateToken)
            .WithName("CreateToken")
            .WithSummary("Returns a token for a username and password.")
            .WithDescription("Send the token to the other endpoints in the header Authorization: Bearer.")
            .ProducesProblem(StatusCodes.Status400BadRequest);

    /// <summary>Creates a token.</summary>
    /// <param name="request">The login.</param>
    /// <param name="issuer">Checks the login.</param>
    /// <returns>The token, or <c>401</c> if the login is wrong.</returns>
    private static Results<Ok<TokenResponse>, ProblemHttpResult> CreateToken(TokenRequest request, TokenIssuer issuer) =>
        issuer.Issue(request) is { } token
            ? TypedResults.Ok(token)
            : TypedResults.Problem(
                "The username or password is wrong.", statusCode: StatusCodes.Status401Unauthorized);
}
