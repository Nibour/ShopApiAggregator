using System.Text.Json;
using System.Text.Json.Serialization;

namespace ShopApiAggregator.Infrastructure.Shops.Shopify;

/// <summary>Reads Shopify's answers. A missing value is an error.</summary>
[JsonSourceGenerationOptions(
    JsonSerializerDefaults.Web, RespectNullableAnnotations = true, RespectRequiredConstructorParameters = true)]
[JsonSerializable(typeof(ShopifySearchResponse))]
[JsonSerializable(typeof(ShopifyProduct))]
internal sealed partial class ShopifyJson : JsonSerializerContext;
