using System.Text.Json;

namespace ShopApiAggregator.Api.Tests;

public class StatisticsEndpointsTests
{
    [Test]
    public async Task GetStatistics_NoRequestsYet_ListsEveryApi()
    {
        await using var factory = new ApiFactory();
        var client = await factory.CreateLoggedInClientAsync();

        var apis = (await client.GetJsonAsync("/api/v1/statistics")).GetProperty("apis");

        await Assert.That(apis.GetTexts("name").SequenceEqual(
            ["Computer Lounge", "EliteHubs", "Kryptronix", "Frankfurter"])).IsTrue();
        await Assert.That(apis[0].GetRawText()).IsEqualTo(
            """{"name":"Computer Lounge","totalRequests":0,"failedRequests":0,"averageResponseTimeMs":null,"buckets":[{"name":"fast","requests":0,"averageResponseTimeMs":null},{"name":"average","requests":0,"averageResponseTimeMs":null},{"name":"slow","requests":0,"averageResponseTimeMs":null}]}""");
    }

    [Test]
    public async Task GetStatistics_AfterRepeatedSearch_CountsRealRequestsOnly()
    {
        await using var factory = new ApiFactory();
        var client = await factory.CreateLoggedInClientAsync();
        await client.GetJsonAsync("/api/v1/offers?search=rtx 5070");
        await client.GetJsonAsync("/api/v1/offers?search=RTX  5070&sortBy=price");

        var apis = (await client.GetJsonAsync("/api/v1/statistics")).GetProperty("apis");

        foreach (var api in apis.EnumerateArray())
        {
            await Assert.That(api.GetProperty("totalRequests").GetInt32()).IsEqualTo(1);
            await Assert.That(api.GetProperty("failedRequests").GetInt32()).IsEqualTo(0);
            await Assert.That(api.GetProperty("averageResponseTimeMs").ValueKind).IsEqualTo(JsonValueKind.Number);
        }
    }

    [Test]
    public async Task GetStatistics_ShopFails_CountsTheRetryAndBothFailures()
    {
        await using var factory = new ApiFactory();
        factory.ExternalApis.Fail(FakeExternalApis.EliteHubs);
        var client = await factory.CreateLoggedInClientAsync();
        await client.GetJsonAsync("/api/v1/offers?search=rtx");

        var eliteHubs = (await client.GetJsonAsync("/api/v1/statistics")).GetProperty("apis")[1];

        await Assert.That(eliteHubs.GetProperty("totalRequests").GetInt32()).IsEqualTo(2);
        await Assert.That(eliteHubs.GetProperty("failedRequests").GetInt32()).IsEqualTo(2);
    }
}
