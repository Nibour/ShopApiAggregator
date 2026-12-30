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
    [Arguments("", "search", "2 to 100 characters")]
    [Arguments("search=", "search", "2 to 100 characters")]
    [Arguments("search=a", "search", "2 to 100 characters")]
    [Arguments("search=%20a%20", "search", "2 to 100 characters")]
    [Arguments("search=rtx&shop=nope", "shop", "Computer Lounge, EliteHubs, Kryptronix")]
    [Arguments("search=rtx&sortBy=nope", "sortBy", "Relevance, Price, Name")]
    [Arguments("search=rtx&sortBy=price", "sortBy", "Relevance, Price, Name")]
    [Arguments("search=rtx&sortOrder=nope", "sortOrder", "Ascending, Descending")]
    [Arguments("search=rtx&minPrice=-1", "minPrice", "negative")]
    [Arguments("search=rtx&maxPrice=-1", "maxPrice", "negative")]
    [Arguments("search=rtx&minPrice=5&maxPrice=1", "minPrice", "maxPrice")]
    [Arguments("search=rtx&minPrice=abc", "minPrice", "number")]
    [Arguments("search=rtx&maxPrice=abc", "maxPrice", "number")]
    [Arguments("search=rtx&minPrice=1,5", "minPrice", "number")]
    [Arguments("search=rtx&inStock=maybe", "inStock", "true")]
    [Arguments("search=rtx&currency=ZZZ", "currency", "/api/v1/currencies")]
    public async Task Search_InvalidInput_ReturnsProblemDetails(string parameters, string field, string expectedHint)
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
            "/api/v1/offers?search=a&minPrice=abc&sortBy=nope&currency=ZZZ", HttpStatusCode.BadRequest);

        await Assert.That(problem.GetProperty("errors").EnumerateObject().Select(error => error.Name))
            .IsEquivalentTo(["search", "minPrice", "sortBy"]);
        await Assert.That(factory.ExternalApis.TotalRequests).IsEqualTo(0);
    }

    [Test]
    [Arguments("")]
    [Arguments("%20")]
    public async Task Search_EmptyOptionalParameters_AreIgnored(string empty)
    {
        await using var factory = new ApiFactory();
        var client = await factory.CreateLoggedInClientAsync();

        string[] parameters =
            ["shop", "category", "currency", "minPrice", "maxPrice", "inStock", "sortBy", "sortOrder"];

        var answer = await client.GetJsonAsync(
            $"/api/v1/offers?search=rtx&{string.Join('&', parameters.Select(parameter => $"{parameter}={empty}"))}");

        var offers = answer.GetProperty("offers");
        await Assert.That(offers.GetArrayLength()).IsEqualTo(4);
        await Assert.That(offers.GetTexts("convertedCurrency").Distinct()).IsEquivalentTo(["EUR"]);
    }
}
