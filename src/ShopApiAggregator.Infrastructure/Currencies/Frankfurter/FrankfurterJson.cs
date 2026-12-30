using System.Text.Json;
using System.Text.Json.Serialization;

namespace ShopApiAggregator.Infrastructure.Currencies.Frankfurter;

/// <summary>Reads Frankfurter's answers. A missing value is an error.</summary>
[JsonSourceGenerationOptions(
    JsonSerializerDefaults.Web,
    PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower,
    RespectNullableAnnotations = true,
    RespectRequiredConstructorParameters = true)]
[JsonSerializable(typeof(IReadOnlyList<FrankfurterRate>))]
[JsonSerializable(typeof(IReadOnlyList<FrankfurterCurrency>))]
internal sealed partial class FrankfurterJson : JsonSerializerContext;
