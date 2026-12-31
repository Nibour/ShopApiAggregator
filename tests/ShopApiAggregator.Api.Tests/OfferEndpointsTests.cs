using System.Net;

namespace ShopApiAggregator.Api.Tests;

public class OfferEndpointsTests
{
    [Test]
    public async Task Search_AllSourcesWork_ReturnsOffersFromEveryShop()
    {
        await using var factory = new ApiFactory();
        var client = await factory.CreateLoggedInClientAsync();

        var answer = await client.GetJsonAsync("/api/v1/offers?search=rtx 5070");

        await Assert.That(answer.EnumerateObject().Select(field => field.Name)).IsEquivalentTo(["offers"]);
        var offers = answer.GetProperty("offers");
        await Assert.That(offers.GetTexts("shop").SequenceEqual(
            ["Computer Lounge", "EliteHubs", "Kryptronix", "Computer Lounge"])).IsTrue();
        await Assert.That(offers.GetTexts("convertedCurrency").Distinct()).IsEquivalentTo(["EUR"]);
        await Assert.That(offers[0].GetRawText()).IsEqualTo(
            """{"shop":"Computer Lounge","name":"ASUS GeForce RTX 5070 Ti TUF","category":"Nvidia GeForce Graphics Card","price":3199.00,"currency":"NZD","convertedPrice":1611.51,"convertedCurrency":"EUR","inStock":true,"url":"https://www.computerlounge.co.nz/products/asus-tuf"}""");
    }

    [Test]
    public async Task Search_CurrencyGiven_ConvertsPrices()
    {
        await using var factory = new ApiFactory();
        var client = await factory.CreateLoggedInClientAsync();

        var answer = await client.GetJsonAsync("/api/v1/offers?search=rtx&shop=elitehubs&currency=inr");

        var offer = answer.GetProperty("offers").EnumerateArray().Single();
        await Assert.That(offer.GetProperty("convertedPrice").GetDecimal()).IsEqualTo(107618.00m);
        await Assert.That(offer.GetProperty("price").GetDecimal()).IsEqualTo(107618.00m);
        await Assert.That(offer.GetProperty("convertedCurrency").GetString()).IsEqualTo("INR");
    }

    [Test]
    [Arguments("shop=COMPUTER LOUNGE", "ASUS GeForce RTX 5070 Ti TUF|Prism RTX 5070 Gaming PC")]
    [Arguments("category=graphic&maxPrice=1500&sortBy=Price", "Zotac RTX 5070 Solid|MSI GeForce RTX 5070 Shadow")]
    [Arguments("category=graphic&minPrice=1000&sortBy=Price&sortOrder=Descending", "ASUS GeForce RTX 5070 Ti TUF|MSI GeForce RTX 5070 Shadow")]
    [Arguments("inStock=false", "Zotac RTX 5070 Solid")]
    [Arguments("inStock=true&sortBy=Name&sortOrder=Descending", "Prism RTX 5070 Gaming PC|MSI GeForce RTX 5070 Shadow|ASUS GeForce RTX 5070 Ti TUF")]
    public async Task Search_FiltersAndSorting_AreApplied(string parameters, string expectedNames)
    {
        await using var factory = new ApiFactory();
        var client = await factory.CreateLoggedInClientAsync();

        var answer = await client.GetJsonAsync($"/api/v1/offers?search=rtx&{parameters}");

        await Assert.That(string.Join('|', answer.GetProperty("offers").GetTexts("name"))).IsEqualTo(expectedNames);
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Search_OneShopDown_ReturnsOtherOffers(bool sendsHtml)
    {
        await using var factory = new ApiFactory();
        if (sendsHtml)
        {
            factory.ExternalApis.SendHtml(FakeExternalApis.ComputerLounge);
        }
        else
        {
            factory.ExternalApis.Fail(FakeExternalApis.ComputerLounge);
        }
        var client = await factory.CreateLoggedInClientAsync();

        var answer = await client.GetJsonAsync("/api/v1/offers?search=rtx");

        await Assert.That(answer.GetProperty("offers").GetTexts("shop")).IsEquivalentTo(["EliteHubs", "Kryptronix"]);
    }

    [Test]
    public async Task Search_AllShopsDown_ReturnsEmptyList()
    {
        await using var factory = new ApiFactory();
        foreach (var shop in FakeExternalApis.Shops)
        {
            factory.ExternalApis.Fail(shop);
        }
        var client = await factory.CreateLoggedInClientAsync();

        var answer = await client.GetJsonAsync("/api/v1/offers?search=rtx");

        await Assert.That(answer.GetRawText()).IsEqualTo("""{"offers":[]}""");
    }

    [Test]
    public async Task Search_NoExchangeRates_ReturnsOffersWithoutConvertedPrices()
    {
        await using var factory = new ApiFactory();
        factory.ExternalApis.Fail(FakeExternalApis.Frankfurter);
        var client = await factory.CreateLoggedInClientAsync();

        var answer = await client.GetJsonAsync("/api/v1/offers?search=rtx&shop=elitehubs&currency=USD");

        await Assert.That(answer.GetProperty("offers")[0].GetProperty("convertedPrice").GetRawText()).IsEqualTo("null");
    }

    [Test]
    [Arguments("search=", "search", "required")]
    [Arguments("search=a", "search", "minimum length of 2")]
    [Arguments("search=rtx&shop=nope", "shop", "Computer Lounge, EliteHubs, Kryptronix")]
    [Arguments("search=rtx&minPrice=-1", "minPrice", "negative")]
    [Arguments("search=rtx&maxPrice=-1", "maxPrice", "negative")]
    [Arguments("search=rtx&minPrice=5&maxPrice=1", "minPrice", "maxPrice")]
    [Arguments("search=rtx&minPrice=99,90", "minPrice", "99.90")]
    [Arguments("search=rtx&maxPrice=99,90", "maxPrice", "99.90")]
    [Arguments("search=rtx&minPrice=99,90&maxPrice=150", "minPrice", "99.90")]
    [Arguments("search=rtx&minPrice=50&maxPrice=4,5", "maxPrice", "99.90")]
    [Arguments("search=rtx&currency=ZZZ", "currency", "/api/v1/currencies")]
    [Arguments("search=rtx&currency=Euro", "currency", "length of 3")]
    public async Task Search_InvalidInput_NamesTheParameter(string parameters, string field, string expectedHint)
    {
        await using var factory = new ApiFactory();
        var client = await factory.CreateLoggedInClientAsync();

        var problem = await client
            .GetProblemAsync($"/api/v1/offers?{parameters}", HttpStatusCode.BadRequest);

        var errors = problem.GetProperty("errors");
        await Assert.That(errors.EnumerateObject().Select(error => error.Name)).IsEquivalentTo([field]);
        await Assert.That(errors.GetProperty(field)[0].GetString()).Contains(expectedHint);
        await Assert.That(FakeExternalApis.Shops.Sum(factory.ExternalApis.CountRequests)).IsEqualTo(0);
    }

    [Test]
    [Arguments("shop=elitehubs", "Search")]
    [Arguments("search=rtx&sortBy=nope", "SortBy")]
    [Arguments("search=rtx&sortOrder=nope", "SortOrder")]
    [Arguments("search=rtx&minPrice=abc", "MinPrice")]
    [Arguments("search=rtx&maxPrice=", "MaxPrice")]
    [Arguments("search=rtx&inStock=maybe", "InStock")]
    public async Task Search_UnreadableInput_NamesTheParameterInTheDetail(string parameters, string expectedName)
    {
        await using var factory = new ApiFactory();
        var client = await factory.CreateLoggedInClientAsync();

        var problem = await client
            .GetProblemAsync($"/api/v1/offers?{parameters}", HttpStatusCode.BadRequest);

        await Assert.That(problem.TryGetProperty("detail", out var detail)).IsTrue();
        await Assert.That(detail.GetString()).Contains(expectedName);
        await Assert.That(factory.ExternalApis.TotalRequests).IsEqualTo(0);
    }

    [Test]
    public async Task Search_UnreadableInputWithoutAcceptingJson_StillReturns400()
    {
        await using var factory = new ApiFactory();
        var client = await factory.CreateLoggedInClientAsync();
        client.DefaultRequestHeaders.Accept.ParseAdd("text/html");

        using var response = await client.GetAsync("/api/v1/offers?search=rtx&minPrice=abc");

        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.BadRequest);
    }

    [Test]
    [Arguments(2, HttpStatusCode.OK)]
    [Arguments(100, HttpStatusCode.OK)]
    [Arguments(101, HttpStatusCode.BadRequest)]
    public async Task Search_LengthAtTheLimit_IsChecked(int length, HttpStatusCode expected)
    {
        await using var factory = new ApiFactory();
        var client = await factory.CreateLoggedInClientAsync();

        using var response = await client.GetAsync($"/api/v1/offers?search={new string('a', length)}");

        await Assert.That(response.StatusCode).IsEqualTo(expected);
    }

    [Test]
    public async Task Search_SeveralErrors_ReportsThemTogetherWithoutAnyRequest()
    {
        await using var factory = new ApiFactory();
        var client = await factory.CreateLoggedInClientAsync();

        var problem = await client.GetProblemAsync(
            "/api/v1/offers?search=a&minPrice=-1&maxPrice=-1&currency=ZZZ", HttpStatusCode.BadRequest);

        await Assert.That(problem.GetProperty("errors").EnumerateObject().Select(error => error.Name))
            .IsEquivalentTo(["search", "minPrice", "maxPrice"]);
        await Assert.That(factory.ExternalApis.TotalRequests).IsEqualTo(0);
    }
}
