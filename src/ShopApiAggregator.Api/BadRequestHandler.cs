using Microsoft.AspNetCore.Diagnostics;

namespace ShopApiAggregator.Api;

/// <summary>Tells the user which part of a request couldn't be read.</summary>
/// <param name="problems">Writes the answer.</param>
internal sealed class BadRequestHandler(IProblemDetailsService problems) : IExceptionHandler
{
    /// <inheritdoc/>
    /// <remarks>Without this, the answer would only be "Bad Request".</remarks>
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not BadHttpRequestException badRequest)
        {
            return false;
        }

        httpContext.Response.StatusCode = badRequest.StatusCode;

        return await problems.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = { Status = badRequest.StatusCode, Detail = badRequest.Message }
        });
    }
}
