using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace ReviewPlatform.IntegrationTests;

public sealed class SystemEndpointTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public SystemEndpointTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.WithWebHostBuilder(builder =>
            {
                builder.UseSetting("https_port", "443");
                builder.ConfigureLogging(logging => logging.ClearProviders());
                builder.ConfigureServices(services =>
                    services.AddDataProtection().UseEphemeralDataProtectionProvider());
            })
            .CreateClient(new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost")
            });
    }

    [Fact]
    public async Task GetSystemStatus_ReturnsSuccess()
    {
        var response = await _client.GetAsync("/api/v1/system");

        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.OK, $"Expected 200 but got {(int)response.StatusCode}: {body}");
        var payload = await response.Content.ReadAsStringAsync();
        Assert.Contains("NPlatform.Api", payload, StringComparison.Ordinal);
    }

    [Fact]
    public async Task LivenessEndpoint_DoesNotRequireDatabase()
    {
        var response = await _client.GetAsync("/health/live");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task CsrfEndpoint_IssuesTokenAndCookie()
    {
        var response = await _client.GetAsync("/api/v1/auth/csrf");

        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.OK, $"Expected 200 but got {(int)response.StatusCode}: {body}");
        Assert.True(response.Headers.TryGetValues("Set-Cookie", out var cookies));
        Assert.Contains(cookies, value => value.Contains("reviewplatform-csrf", StringComparison.Ordinal));
    }

    [Fact]
    public async Task LoginWithoutCsrfToken_IsRejectedBeforeCredentialProcessing()
    {
        var response = await _client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email = "nobody@example.com",
            password = "NotARealPassword123!",
            tenantSlug = "demo"
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task OpenApi_ContainsPhaseThreePublicSurveyRoutes()
    {
        var response = await _client.GetAsync("/openapi/v1.json");
        var document = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("/api/v1/public/surveys/{qrToken}", document, StringComparison.Ordinal);
        Assert.Contains("/api/v1/public/survey-sessions/feedback", document, StringComparison.Ordinal);
        Assert.Contains("/api/v1/feedback/{id}/status", document, StringComparison.Ordinal);
    }
}
