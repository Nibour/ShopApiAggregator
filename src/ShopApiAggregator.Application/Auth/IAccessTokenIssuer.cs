namespace ShopApiAggregator.Application.Auth;

/// <summary>Creates access tokens.</summary>
public interface IAccessTokenIssuer
{
    /// <summary>Creates a signed access token.</summary>
    /// <param name="username">The user it is for.</param>
    /// <returns>The token.</returns>
    string Create(string username);
}
