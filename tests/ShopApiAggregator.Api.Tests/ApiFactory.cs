using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http;

namespace ShopApiAggregator.Api.Tests;

/// <summary>Runs the whole application with its real settings and fake external APIs.</summary>
internal sealed class ApiFactory : WebApplicationFactory<Program>
{
    public const string TokenPath = "/api/v1/auth/token";
    public const string RefreshPath = "/api/v1/auth/refresh";

    public FakeExternalApis ExternalApis { get; } = new();

    public string Environment { get; init; } = "Development";

    /// <summary>Gets the settings that replace those from the settings files.</summary>
    public IReadOnlyDictionary<string, string> Settings { get; init; } = new Dictionary<string, string>();

    /// <summary>Creates a client that sends the token of the demo user.</summary>
    public async Task<HttpClient> CreateLoggedInClientAsync()
    {
        var client = CreateClient();
        using var response = await client.PostAsJsonAsync(TokenPath, new { username = "demo", password = "demo" });
        response.EnsureSuccessStatusCode();
        var answer = await response.Content.ReadFromJsonAsync<JsonElement>();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", answer.GetProperty("accessToken").GetString());

        return client;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(Environment);
        builder.UseSetting("Http:Resilience:Retry:Delay", "00:00:00.001");
        foreach (var (name, value) in Settings)
        {
            builder.UseSetting(name, value);
        }

        // Refit sets the network handler of each client itself, so the stand-in must be set after that.
        builder.ConfigureTestServices(services => services.PostConfigureAll<HttpClientFactoryOptions>(options =>
            options.HttpMessageHandlerBuilderActions.Add(client => client.PrimaryHandler = ExternalApis)));
    }
}
