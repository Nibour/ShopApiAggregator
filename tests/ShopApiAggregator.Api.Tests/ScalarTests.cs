using System.Net;

namespace ShopApiAggregator.Api.Tests;

public class ScalarTests
{
    private const string PagePath = "/scalar/";

    private static readonly Dictionary<string, string> ProductionSettings = new()
    {
        ["Auth:Username"] = "owner",
        ["Auth:Password"] = "secret",
        ["Auth:SigningKey"] = "a-signing-key-with-more-than-32-bytes"
    };

    [Test]
    public async Task Page_Development_ShowsTheOpenApiDocumentWithoutLogin()
    {
        await using var factory = new ApiFactory();

        using var response = await factory.CreateClient().GetAsync(PagePath);
        var page = await response.Content.ReadAsStringAsync();

        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(response.Content.Headers.ContentType?.MediaType).IsEqualTo("text/html");
        await Assert.That(page).Contains("openapi/v1.json");
    }

    /// <summary>The page must not send anything to other companies.</summary>
    [Test]
    public async Task Page_Development_UsesNothingFromOutside()
    {
        await using var factory = new ApiFactory();

        var page = await factory.CreateClient().GetStringAsync(PagePath);

        await Assert.That(page).DoesNotContain("https://");
        await Assert.That(page).Contains("\"telemetry\":false");
        await Assert.That(page).Contains("\"showDeveloperTools\":\"never\"");
        await Assert.That(page).Contains("\"hideClientButton\":true");
        await Assert.That(page).Contains("\"agent\":{\"disabled\":true}");
        await Assert.That(page).Contains("\"mcp\":{\"disabled\":true}");
    }

    [Test]
    [Arguments(PagePath)]
    [Arguments("/openapi/v1.json")]
    public async Task Documentation_Production_DoesNotExist(string path)
    {
        await using var factory = new ApiFactory { Environment = "Production", Settings = ProductionSettings };

        using var response = await factory.CreateClient().GetAsync(path);

        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.NotFound);
    }
}
