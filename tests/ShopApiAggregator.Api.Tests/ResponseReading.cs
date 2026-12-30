using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace ShopApiAggregator.Api.Tests;

internal static class ResponseReading
{
    /// <summary>Requests a path that must succeed, and reads the answer.</summary>
    public static async Task<JsonElement> GetJsonAsync(this HttpClient client, string path)
    {
        using var response = await client.GetAsync(path);
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);

        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    /// <summary>Requests a path that must fail, and reads the problem.</summary>
    public static async Task<JsonElement> GetProblemAsync(
        this HttpClient client, string path, HttpStatusCode expectedStatus)
    {
        using var response = await client.GetAsync(path);
        await Assert.That(response.StatusCode).IsEqualTo(expectedStatus);
        await Assert.That(response.Content.Headers.ContentType?.MediaType).IsEqualTo("application/problem+json");

        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    public static IReadOnlyList<string> GetTexts(this JsonElement list, string property) =>
        list.EnumerateArray().Select(item => item.GetProperty(property).GetString() ?? string.Empty).ToList();
}
