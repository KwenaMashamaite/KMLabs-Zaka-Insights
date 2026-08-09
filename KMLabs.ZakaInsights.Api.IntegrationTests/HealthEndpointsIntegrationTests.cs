using System.Net;
using KMLabs.ZakaInsights.Api.IntegrationTests.Support;

namespace KMLabs.ZakaInsights.Api.IntegrationTests;

[TestFixture]
[NonParallelizable]
internal sealed class HealthEndpointsIntegrationTests : AuthenticatedIntegrationTestBase
{
    [Test]
    public async Task Health_WithoutAccessToken_ReturnsHealthy()
    {
        var response = await Client.GetAsync("/health");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(await response.Content.ReadAsStringAsync(), Is.EqualTo("Healthy"));
    }
}
