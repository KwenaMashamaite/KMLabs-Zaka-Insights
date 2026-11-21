using System.Net;
using KMLabs.ZakaInsights.Api.IntegrationTests.Support;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;

namespace KMLabs.ZakaInsights.Api.IntegrationTests.Cors;

[TestFixture]
[NonParallelizable]
internal sealed class CorsPolicyTests
{
    private const string AllowedOrigin = "https://app.example.com";

    private TestApplicationFactory _factory = null!;

    [SetUp]
    public void SetUp()
    {
        _factory = new TestApplicationFactory();
    }

    [TearDown]
    public void TearDown()
    {
        _factory.Dispose();
    }

    [Test]
    public async Task Preflight_ConfiguredOriginWithTrailingSlash_AllowsOriginAndRequestedMethod()
    {
        using var client = CreateClientWithAllowedOrigins(AllowedOrigin + "/");

        var response = await client.SendAsync(CreatePreflight(AllowedOrigin));

        Assert.Multiple(() =>
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
            Assert.That(
                response.Headers.GetValues("Access-Control-Allow-Origin"),
                Is.EqualTo(new[] { AllowedOrigin }));
            Assert.That(
                response.Headers.GetValues("Access-Control-Allow-Methods"),
                Is.EqualTo(new[] { "POST" }));
            Assert.That(
                response.Headers.GetValues("Access-Control-Allow-Headers"),
                Is.EqualTo(new[] { "content-type" }));
            Assert.That(response.Headers.Contains("Access-Control-Allow-Credentials"), Is.False);
        });
    }

    [Test]
    public async Task Get_ConfiguredOrigin_ExposesContentDispositionHeader()
    {
        using var client = CreateClientWithAllowedOrigins(AllowedOrigin);
        using var request = new HttpRequestMessage(HttpMethod.Get, "/health");
        request.Headers.Add("Origin", AllowedOrigin);

        var response = await client.SendAsync(request);

        Assert.Multiple(() =>
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(
                response.Headers.GetValues("Access-Control-Allow-Origin"),
                Is.EqualTo(new[] { AllowedOrigin }));
            Assert.That(
                response.Headers.GetValues("Access-Control-Expose-Headers"),
                Is.EqualTo(new[] { "Content-Disposition" }));
        });
    }

    [Test]
    public async Task Preflight_UnconfiguredOrigin_OmitsAllowOriginHeader()
    {
        using var client = CreateClientWithAllowedOrigins(AllowedOrigin);

        var response = await client.SendAsync(CreatePreflight("https://evil.example.net"));

        Assert.That(response.Headers.Contains("Access-Control-Allow-Origin"), Is.False);
    }

    [Test]
    public async Task Preflight_NoOriginsConfigured_OmitsAllowOriginHeader()
    {
        using var client = _factory.CreateClient();

        var response = await client.SendAsync(CreatePreflight(AllowedOrigin));

        Assert.That(response.Headers.Contains("Access-Control-Allow-Origin"), Is.False);
    }

    private HttpClient CreateClientWithAllowedOrigins(string origin)
    {
        return _factory
            .WithWebHostBuilder(builder => builder.ConfigureAppConfiguration((_, configuration) =>
            {
                configuration.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Cors:AllowedOrigins:0"] = origin
                });
            }))
            .CreateClient();
    }

    private static HttpRequestMessage CreatePreflight(string origin)
    {
        var request = new HttpRequestMessage(HttpMethod.Options, "/api/auth/login");
        request.Headers.Add("Origin", origin);
        request.Headers.Add("Access-Control-Request-Method", "POST");
        request.Headers.Add("Access-Control-Request-Headers", "content-type");

        return request;
    }
}
