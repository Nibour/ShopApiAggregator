using System.Text.Json;
using System.Text.Json.Serialization;

namespace ShopApiAggregator.Infrastructure.Shops.WooCommerce;

/// <summary>Reads WooCommerce's answers. A missing value is an error.</summary>
[JsonSourceGenerationOptions(
    JsonSerializerDefaults.Web,
    PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower,
    RespectNullableAnnotations = true,
    RespectRequiredConstructorParameters = true)]
[JsonSerializable(typeof(IReadOnlyList<JsonElement>))]
[JsonSerializable(typeof(WooCommerceProduct))]
internal sealed partial class WooCommerceJson : JsonSerializerContext;
