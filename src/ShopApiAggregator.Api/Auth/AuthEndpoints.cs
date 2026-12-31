using Microsoft.AspNetCore.Http.HttpResults;
using ShopApiAggregator.Api.Auth.Dto;
using ShopApiAggregator.Application.Auth;

namespace ShopApiAggregator.Api.Auth;

internal static class AuthEndpoints
{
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

    private static async Task<Results<Ok<TokenResponse>, ProblemHttpResult>> CreateTokenAsync(
        TokenRequest request, LoginService logins, CancellationToken cancellationToken) =>
        Answer(
            await logins.LogInAsync(request.Username, request.Password, cancellationToken),
            "The username or password is wrong.");

    private static async Task<Results<Ok<TokenResponse>, ProblemHttpResult>> RefreshTokenAsync(
        RefreshRequest request, LoginService logins, CancellationToken cancellationToken) =>
        Answer(
            await logins.RefreshAsync(request.RefreshToken, cancellationToken),
            "The refresh token is unknown, expired or already used. Please log in again.");

    private static Results<Ok<TokenResponse>, ProblemHttpResult> Answer(LoginTokens? tokens, string problem) =>
        tokens is null
            ? TypedResults.Problem(problem, statusCode: StatusCodes.Status401Unauthorized)
            : TypedResults.Ok(tokens.ToResponse());
}
