using System.Net;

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
    public async Task OpenApi_Document_DescribesEveryEndpoint()
    {
        await using var factory = new ApiFactory();

        var paths = (await factory.CreateClient().GetJsonAsync("/openapi/v1.json")).GetProperty("paths");

        await Assert.That(paths.EnumerateObject().Select(path => path.Name)).IsEquivalentTo(
            ["/api/v1/offers", "/api/v1/shops", "/api/v1/currencies", "/api/v1/statistics", ApiFactory.TokenPath]);
        foreach (var path in paths.EnumerateObject())
        {
            var operation = path.Value.GetProperty(path.Name == ApiFactory.TokenPath ? "post" : "get");
            await Assert.That(operation.GetProperty("operationId").GetString()).IsNotEmpty();
            await Assert.That(operation.GetProperty("summary").GetString()).IsNotEmpty();
            await Assert.That(operation.GetProperty("tags").GetArrayLength()).IsEqualTo(1);
        }

        var search = paths.GetProperty("/api/v1/offers").GetProperty("get");
        await Assert.That(search.GetProperty("responses").EnumerateObject().Select(response => response.Name))
            .IsEquivalentTo(["200", "400", "401"]);
        await Assert.That(search.GetProperty("parameters").GetTexts("name")).IsEquivalentTo(
            ["search", "shop", "category", "currency", "minPrice", "maxPrice", "inStock", "sortBy", "sortOrder"]);
        await Assert.That(search.GetProperty("parameters").GetTexts("description").All(text => text.Length > 0)).IsTrue();
        await Assert.That(paths.GetProperty("/api/v1/currencies").GetProperty("get").GetProperty("responses")
            .EnumerateObject().Select(response => response.Name)).IsEquivalentTo(["200", "401", "503"]);
    }
}
