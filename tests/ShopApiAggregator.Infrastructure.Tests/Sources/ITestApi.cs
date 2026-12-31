using Refit;

namespace ShopApiAggregator.Infrastructure.Tests.Sources;

/// <summary>A small external API, to see the exceptions Refit really throws.</summary>
internal interface ITestApi
{
    [Get("/answer")]
    Task<TestAnswer> GetAsync(CancellationToken cancellationToken);
}

internal sealed record TestAnswer(string Text);
