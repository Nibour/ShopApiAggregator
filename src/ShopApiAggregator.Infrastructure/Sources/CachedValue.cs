using System.ComponentModel;

namespace ShopApiAggregator.Infrastructure.Sources;

/// <summary>Wraps data for the cache.</summary>
/// <typeparam name="T">The type of the data.</typeparam>
/// <param name="Value">The data, which must not change after it was fetched.</param>
/// <remarks>The attribute tells the cache to hand out the data itself instead of making a copy for every search.</remarks>
[ImmutableObject(true)]
internal sealed record CachedValue<T>(T Value);
