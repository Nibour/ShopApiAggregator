using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace ShopApiAggregator.Infrastructure.Http;

/// <summary>How the answers of the sources are read. A missing value is an error.</summary>
/// <remarks>Refit can't read an answer if the options have no type resolver.</remarks>
internal static class SourceJson
{
    /// <summary>Gets the options for answers with names such as <c>minorUnit</c>.</summary>
    public static JsonSerializerOptions CamelCase { get; } = new(JsonSerializerDefaults.Web)
    {
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
        TypeInfoResolver = new DefaultJsonTypeInfoResolver()
    };

    /// <summary>Gets the options for answers with names such as <c>minor_unit</c>.</summary>
    public static JsonSerializerOptions SnakeCase { get; } =
        new(CamelCase) { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower };
}
