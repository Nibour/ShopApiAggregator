using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace ShopApiAggregator.Api.Tests;

public class LookupEndpointsTests
{
    [Test]
    public async Task GetShops_Always_ListsShopsWithoutCallingThem()
    {
        await using var factory = new ApiFactory();
        var client = await factory.CreateLoggedInClientAsync();

        var answer = await client.GetJsonAsync("/api/v1/shops");

        await Assert.That(answer.GetRawText()).IsEqualTo(
            """{"shops":[{"name":"Computer Lounge","website":"https://www.computerlounge.co.nz/"},{"name":"EliteHubs","website":"https://elitehubs.com/"},{"name":"Kryptronix","website":"https://kryptronix.in/"}]}""");
        await Assert.That(factory.ExternalApis.TotalRequests).IsEqualTo(0);
    }

    [Test]
    public async Task GetCurrencies_Available_ReturnsSortedList()
    {
        await using var factory = new ApiFactory();
        var client = await factory.CreateLoggedInClientAsync();

        var answer = await client.GetJsonAsync("/api/v1/currencies");

        await Assert.That(answer.GetRawText()).IsEqualTo(
            """{"currencies":[{"code":"EUR","name":"Euro"},{"code":"INR","name":"Indian Rupee"},{"code":"USD","name":"United States Dollar"}]}""");
    }

    [Test]
    public async Task GetCurrencies_Unavailable_Returns503()
    {
        await using var factory = new ApiFactory();
        factory.ExternalApis.Fail(FakeExternalApis.Frankfurter);
        var client = await factory.CreateLoggedInClientAsync();

        var problem = await client
            .GetProblemAsync("/api/v1/currencies", HttpStatusCode.ServiceUnavailable);

        await Assert.That(problem.GetProperty("detail").GetString()).Contains("currencies");
    }

    [Test]
    public async Task UnknownPath_Always_Returns404AsProblemDetails()
    {
        await using var factory = new ApiFactory();

        await factory.CreateClient().GetProblemAsync("/api/v1/nope", HttpStatusCode.NotFound);
    }

    [Test]
    public async Task Request_OverHttp_IsNotRedirected()
    {
        await using var factory = new ApiFactory
        {
            Settings = new Dictionary<string, string> { ["HTTPS_PORT"] = "7285" }
        };
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        using var response = await client.GetAsync("/openapi/v1.json");

        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
    }

    [Test]
    public async Task OpenApi_Document_DescribesEveryEndpoint()
    {
        await using var factory = new ApiFactory();

        var document = await factory.CreateClient().GetJsonAsync("/openapi/v1.json");

        var paths = document.GetProperty("paths");
        await Assert.That(paths.EnumerateObject().Select(path => path.Name)).IsEquivalentTo(
            ["/api/v1/offers", "/api/v1/shops", "/api/v1/currencies", "/api/v1/statistics", ApiFactory.TokenPath,
                ApiFactory.RefreshPath]);
        foreach (var path in paths.EnumerateObject())
        {
            var operation = path.Value.GetProperty(path.Name.StartsWith("/api/v1/auth/", StringComparison.Ordinal) ? "post" : "get");
            await Assert.That(operation.GetProperty("operationId").GetString()).IsNotEmpty();
            await Assert.That(operation.GetProperty("summary").GetString()).IsNotEmpty();
            await Assert.That(operation.GetProperty("tags").GetArrayLength()).IsEqualTo(1);
        }

        var search = paths.GetProperty("/api/v1/offers").GetProperty("get");
        await Assert.That(search.GetProperty("responses").EnumerateObject().Select(response => response.Name))
            .IsEquivalentTo(["200", "400", "401"]);
        await Assert.That(search.GetProperty("parameters").GetTexts("name")).IsEquivalentTo(
            ["search", "shop", "category", "currency", "minPrice", "maxPrice", "inStock", "sortBy", "sortOrder"]);
        await Assert.That(GetValues(document, "sortBy")).IsEqualTo("Relevance, Price, Name");
        await Assert.That(GetValues(document, "sortOrder")).IsEqualTo("Ascending, Descending");
        await Assert.That(search.GetProperty("parameters").EnumerateArray()
            .Where(parameter => parameter.TryGetProperty("required", out var required) && required.GetBoolean())
            .Select(parameter => parameter.GetProperty("name").GetRawText())).IsEquivalentTo(["\"search\""]);
        await Assert.That(search.GetProperty("parameters").GetTexts("description").All(text => text.Length > 0)).IsTrue();
        await Assert.That(paths.GetProperty("/api/v1/currencies").GetProperty("get").GetProperty("responses")
            .EnumerateObject().Select(response => response.Name)).IsEquivalentTo(["200", "401", "503"]);
    }

    /// <summary>Gets the values the document lists for a parameter of the search, there or in a shared type, without <c>null</c>.</summary>
    private static string GetValues(JsonElement document, string parameter)
    {
        var schema = document.GetProperty("paths").GetProperty("/api/v1/offers").GetProperty("get")
            .GetProperty("parameters").EnumerateArray()
            .Single(item => item.GetProperty("name").ValueEquals(parameter)).GetProperty("schema");

        if (schema.TryGetProperty("$ref", out var reference))
        {
            var type = reference.GetString()?.Split('/')[^1] ?? string.Empty;
            schema = document.GetProperty("components").GetProperty("schemas").GetProperty(type);
        }

        return schema.TryGetProperty("enum", out var values)
            ? string.Join(", ", values.EnumerateArray().Where(value => value.ValueKind == JsonValueKind.String))
            : schema.GetRawText();
    }
}
