using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace ShopApiAggregator.Api.Auth;

/// <summary>Describes the login in the OpenAPI document, so that API tools can send the token.</summary>
internal sealed class BearerSecurityTransformer : IOpenApiDocumentTransformer, IOpenApiOperationTransformer
{
    /// <summary>Adds the kind of login to the document.</summary>
    /// <param name="document">The document.</param>
    /// <param name="context">What the document is made from.</param>
    /// <param name="cancellationToken">Not needed.</param>
    /// <returns>A finished task.</returns>
    public Task TransformAsync(
        OpenApiDocument document, OpenApiDocumentTransformerContext context, CancellationToken cancellationToken)
    {
        document.AddComponent(JwtBearerDefaults.AuthenticationScheme, new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            Description = "A token from /api/v1/auth/token."
        });

        return Task.CompletedTask;
    }

    /// <summary>Marks an endpoint that needs a token.</summary>
    /// <param name="operation">The endpoint in the document.</param>
    /// <param name="context">What the endpoint is made from.</param>
    /// <param name="cancellationToken">Not needed.</param>
    /// <returns>A finished task.</returns>
    public Task TransformAsync(
        OpenApiOperation operation, OpenApiOperationTransformerContext context, CancellationToken cancellationToken)
    {
        if (NeedsToken(context.Description.ActionDescriptor.EndpointMetadata))
        {
            var scheme = new OpenApiSecuritySchemeReference(JwtBearerDefaults.AuthenticationScheme, context.Document);
            operation.Security = [new OpenApiSecurityRequirement { [scheme] = [] }];
        }

        return Task.CompletedTask;
    }

    /// <summary>Checks whether an endpoint needs a token.</summary>
    /// <param name="metadata">What is known about the endpoint.</param>
    /// <returns><see langword="true"/> if it does.</returns>
    private static bool NeedsToken(IList<object> metadata) =>
        metadata.OfType<IAuthorizeData>().Any() && !metadata.OfType<IAllowAnonymous>().Any();
}
