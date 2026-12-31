using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace ShopApiAggregator.Api.Tests;

public class AuthTests
{
    private const string SigningKey = "0123456789abcdef0123456789abcdef";
    private const string Application = "ShopApiAggregator";

    [Test]
    [Arguments("/api/v1/offers?search=rtx")]
    [Arguments("/api/v1/shops")]
    [Arguments("/api/v1/currencies")]
    [Arguments("/api/v1/statistics")]
    public async Task Request_NoToken_ReturnsUnauthorized(string path)
    {
        await using var factory = new ApiFactory();

        await factory.CreateClient().GetProblemAsync(path, HttpStatusCode.Unauthorized);

        await Assert.That(factory.ExternalApis.TotalRequests).IsEqualTo(0);
    }

    [Test]
    [Arguments("random text")]
    [Arguments("other key")]
    [Arguments("no signature")]
    [Arguments("expired")]
    [Arguments("wrong audience")]
    [Arguments("wrong issuer")]
    public async Task Request_InvalidToken_ReturnsUnauthorized(string problem)
    {
        await using var factory = CreateFactoryWithKey();
        var token = problem switch
        {
            "random text" => "abc",
            "other key" => CreateToken(key: "another-key-another-key-another-key"),
            "no signature" => CreateToken(key: null),
            "expired" => CreateToken(expiresIn: TimeSpan.FromSeconds(-10)),
            "wrong audience" => CreateToken(audience: "Other"),
            _ => CreateToken(issuer: "Other")
        };

        await CreateClient(factory, token).GetProblemAsync("/api/v1/shops", HttpStatusCode.Unauthorized);
    }

    /// <summary>Shows that the tokens above are only rejected because of their one mistake.</summary>
    [Test]
    public async Task Request_ValidToken_IsAccepted()
    {
        await using var factory = CreateFactoryWithKey();

        await CreateClient(factory, CreateToken()).GetJsonAsync("/api/v1/shops");
    }

    [Test]
    public async Task Token_CorrectLogin_GivesAccess()
    {
        await using var factory = new ApiFactory();
        var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync(
            ApiFactory.TokenPath, new { username = "demo", password = "demo" });

        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        var answer = await response.Content.ReadFromJsonAsync<JsonElement>();
        await Assert.That(answer.EnumerateObject().Select(field => field.Name))
            .IsEquivalentTo(["accessToken", "tokenType", "expiresIn", "refreshToken"]);
        await Assert.That(answer.GetProperty("tokenType").GetString()).IsEqualTo("Bearer");
        await Assert.That(answer.GetProperty("expiresIn").GetInt32()).IsEqualTo(900);
        var token = answer.GetProperty("accessToken").GetString() ?? string.Empty;
        await CreateClient(factory, token).GetJsonAsync("/api/v1/shops");
        var contents = new JsonWebToken(token);
        await Assert.That(contents.ValidTo - contents.ValidFrom).IsEqualTo(TimeSpan.FromMinutes(15));
    }

    [Test]
    [Arguments("""{"username":"demo","password":"wrong"}""")]
    [Arguments("""{"username":"wrong","password":"demo"}""")]
    [Arguments("""{"username":"demo","password":"DEMO"}""")]
    [Arguments("""{"username":"","password":""}""")]
    [Arguments("""{"username":"demo"}""")]
    [Arguments("""{"username":null,"password":null}""")]
    [Arguments("{}")]
    public async Task Token_WrongLogin_ReturnsUnauthorized(string body)
    {
        await using var factory = new ApiFactory();

        using var response = await PostTokenRequestAsync(factory, body);

        await AssertProblemAsync(response, HttpStatusCode.Unauthorized);
    }

    [Test]
    [Arguments("")]
    [Arguments("{")]
    [Arguments("""{"username":1,"password":2}""")]
    public async Task Token_UnreadableBody_ReturnsBadRequest(string body)
    {
        await using var factory = new ApiFactory();

        using var response = await PostTokenRequestAsync(factory, body);

        await AssertProblemAsync(response, HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task Refresh_NewestToken_GivesAccessAgain()
    {
        await using var factory = new ApiFactory();
        var login = await LogInAsync(factory);

        using var response = await PostRefreshRequestAsync(factory, GetRefreshToken(login));

        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        var answer = await response.Content.ReadFromJsonAsync<JsonElement>();
        await Assert.That(answer.EnumerateObject().Select(field => field.Name))
            .IsEquivalentTo(["accessToken", "tokenType", "expiresIn", "refreshToken"]);
        await Assert.That(GetRefreshToken(answer)).IsNotEqualTo(GetRefreshToken(login));
        await CreateClient(factory, answer.GetProperty("accessToken").GetString() ?? string.Empty)
            .GetJsonAsync("/api/v1/shops");
    }

    [Test]
    public async Task Refresh_UsedToken_ReturnsUnauthorizedAndTheNewestStillWorks()
    {
        await using var factory = new ApiFactory();
        var used = GetRefreshToken(await LogInAsync(factory));
        using var refresh = await PostRefreshRequestAsync(factory, used);
        var newest = GetRefreshToken(await refresh.Content.ReadFromJsonAsync<JsonElement>());

        using var usedAgain = await PostRefreshRequestAsync(factory, used);
        using var afterwards = await PostRefreshRequestAsync(factory, newest);

        await AssertProblemAsync(usedAgain, HttpStatusCode.Unauthorized);
        await Assert.That(afterwards.StatusCode).IsEqualTo(HttpStatusCode.OK);
    }

    /// <summary>Many clients send their old access token with every request, also with this one.</summary>
    [Test]
    public async Task Refresh_InvalidAccessTokenInHeader_IsIgnored()
    {
        await using var factory = new ApiFactory();
        var token = GetRefreshToken(await LogInAsync(factory));

        using var response = await CreateClient(factory, "abc")
            .PostAsJsonAsync(ApiFactory.RefreshPath, new { refreshToken = token });

        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
    }

    [Test]
    public async Task Refresh_AccessTokenInsteadOfRefreshToken_ReturnsUnauthorized()
    {
        await using var factory = new ApiFactory();
        var login = await LogInAsync(factory);

        using var response = await PostRefreshRequestAsync(factory, login.GetProperty("accessToken").GetString());

        await AssertProblemAsync(response, HttpStatusCode.Unauthorized);
    }

    [Test]
    public async Task Request_RefreshTokenInsteadOfAccessToken_ReturnsUnauthorized()
    {
        await using var factory = new ApiFactory();
        var token = GetRefreshToken(await LogInAsync(factory));

        await CreateClient(factory, token).GetProblemAsync("/api/v1/shops", HttpStatusCode.Unauthorized);
    }

    [Test]
    [Arguments("{}", HttpStatusCode.Unauthorized)]
    [Arguments("""{"refreshToken":null}""", HttpStatusCode.Unauthorized)]
    [Arguments("""{"refreshToken":"abc"}""", HttpStatusCode.Unauthorized)]
    [Arguments("", HttpStatusCode.BadRequest)]
    [Arguments("{", HttpStatusCode.BadRequest)]
    [Arguments("""{"refreshToken":1}""", HttpStatusCode.BadRequest)]
    public async Task Refresh_WrongBody_ReturnsProblem(string body, HttpStatusCode expected)
    {
        await using var factory = new ApiFactory();
        using var content = new StringContent(body, Encoding.UTF8, "application/json");

        using var response = await factory.CreateClient().PostAsync(ApiFactory.RefreshPath, content);

        await AssertProblemAsync(response, expected);
    }

    [Test]
    [Arguments("Username", null, "The Username field is required")]
    [Arguments("Password", null, "The Password field is required")]
    [Arguments("SigningKey", null, "The SigningKey field is required")]
    [Arguments("SigningKey", "only-31-bytes-0123456789abcdefg", "minimum length of '32'")]
    public async Task Start_ProductionWithoutKeyOrUser_Fails(string setting, string? value, string problem)
    {
        var settings = CreateProductionSettings();
        settings.Remove($"Auth:{setting}");
        if (value is not null)
        {
            settings[$"Auth:{setting}"] = value;
        }

        await using var factory = new ApiFactory { Environment = "Production", Settings = settings };

        var exception = await Assert.That(() => { factory.CreateClient(); }).Throws<OptionsValidationException>();

        await Assert.That(exception?.Message).Contains(problem);
    }

    [Test]
    public async Task Start_ProductionWithKeyAndUser_AcceptsThatUserOnly()
    {
        await using var factory = new ApiFactory { Environment = "Production", Settings = CreateProductionSettings() };

        using var configured = await PostTokenRequestAsync(factory, """{"username":"owner","password":"secret"}""");
        using var demo = await PostTokenRequestAsync(factory, """{"username":"demo","password":"demo"}""");

        await Assert.That(configured.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(demo.StatusCode).IsEqualTo(HttpStatusCode.Unauthorized);
    }

    [Test]
    [Arguments("SigningKey", "", "The SigningKey field is required")]
    [Arguments("SigningKey", "too short", "minimum length of '32'")]
    [Arguments("TokenLifetime", "00:00:00", "TokenLifetime must be above zero")]
    [Arguments("RefreshTokenLifetime", "00:00:00", "RefreshTokenLifetime must be above zero")]
    [Arguments("Issuer", "", "The Issuer field is required")]
    [Arguments("Audience", " ", "The Audience field is required")]
    public async Task Start_WrongSetting_Fails(string setting, string value, string problem)
    {
        await using var factory = new ApiFactory
        {
            Settings = new Dictionary<string, string> { [$"Auth:{setting}"] = value }
        };

        var exception = await Assert.That(() => { factory.CreateClient(); }).Throws<OptionsValidationException>();

        await Assert.That(exception?.Message).Contains(problem);
    }

    [Test]
    public async Task OpenApi_Document_DescribesBearerLogin()
    {
        await using var factory = new ApiFactory();

        var document = await factory.CreateClient().GetJsonAsync("/openapi/v1.json");

        var scheme = document.GetProperty("components").GetProperty("securitySchemes").GetProperty("Bearer");
        await Assert.That(scheme.GetProperty("type").GetString()).IsEqualTo("http");
        await Assert.That(scheme.GetProperty("scheme").GetString()).IsEqualTo("bearer");
        var paths = document.GetProperty("paths");
        string[] publicPaths = [ApiFactory.TokenPath, ApiFactory.RefreshPath];
        foreach (var path in paths.EnumerateObject().Where(path => !publicPaths.Contains(path.Name)))
        {
            var security = path.Value.GetProperty("get").GetProperty("security");
            await Assert.That(security.GetRawText()).Contains("\"Bearer\"");
        }

        foreach (var path in publicPaths)
        {
            await Assert.That(paths.GetProperty(path).GetProperty("post").TryGetProperty("security", out _)).IsFalse();
        }
    }

    private static ApiFactory CreateFactoryWithKey() => new()
    {
        Settings = new Dictionary<string, string> { ["Auth:SigningKey"] = SigningKey }
    };

    private static Dictionary<string, string> CreateProductionSettings() => new()
    {
        ["Auth:Username"] = "owner",
        ["Auth:Password"] = "secret",
        ["Auth:SigningKey"] = SigningKey
    };

    private static string CreateToken(
        string? key = SigningKey,
        TimeSpan? expiresIn = null,
        string audience = Application,
        string issuer = Application) => new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = issuer,
            Audience = audience,
            NotBefore = DateTime.UtcNow.AddHours(-1),
            Expires = DateTime.UtcNow + (expiresIn ?? TimeSpan.FromMinutes(10)),
            SigningCredentials = key is null
                ? null
                : new SigningCredentials(
                    new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)), SecurityAlgorithms.HmacSha256)
        });

    private static HttpClient CreateClient(ApiFactory factory, string token)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        return client;
    }

    private static async Task<JsonElement> LogInAsync(ApiFactory factory)
    {
        using var response = await PostTokenRequestAsync(factory, """{"username":"demo","password":"demo"}""");

        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static string GetRefreshToken(JsonElement answer) =>
        answer.GetProperty("refreshToken").GetString() ?? string.Empty;

    private static Task<HttpResponseMessage> PostRefreshRequestAsync(ApiFactory factory, string? token) =>
        factory.CreateClient().PostAsJsonAsync(ApiFactory.RefreshPath, new { refreshToken = token });

    private static async Task<HttpResponseMessage> PostTokenRequestAsync(ApiFactory factory, string body)
    {
        using var content = new StringContent(body, Encoding.UTF8, "application/json");

        return await factory.CreateClient().PostAsync(ApiFactory.TokenPath, content);
    }

    private static async Task AssertProblemAsync(HttpResponseMessage response, HttpStatusCode expectedStatus)
    {
        await Assert.That(response.StatusCode).IsEqualTo(expectedStatus);
        await Assert.That(response.Content.Headers.ContentType?.MediaType).IsEqualTo("application/problem+json");
    }
}
