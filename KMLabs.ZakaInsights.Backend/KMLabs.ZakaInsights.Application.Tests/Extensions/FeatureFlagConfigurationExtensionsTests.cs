using KMLabs.ZakaInsights.Application.Extensions;
using KMLabs.ZakaInsights.DTOs.Features;
using Microsoft.Extensions.Configuration;

namespace KMLabs.ZakaInsights.Application.Tests.Extensions;

[TestFixture]
internal sealed class FeatureFlagConfigurationExtensionsTests
{
    [TestCase(true)]
    [TestCase(false)]
    public void GetRequiredFeatureState_WithExplicitValue_ReturnsConfiguredState(bool enabled)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [$"FeatureManagement:{FeatureNames.EmailQueueProcessing}"] = enabled.ToString()
            })
            .Build();

        var result = configuration.GetRequiredFeatureState(FeatureNames.EmailQueueProcessing);

        Assert.That(result, Is.EqualTo(enabled));
    }

    [Test]
    public void GetRequiredFeatureState_WithoutConfiguredValue_ThrowsConfigurationError()
    {
        var configuration = new ConfigurationBuilder().Build();

        var exception = Assert.Throws<InvalidOperationException>(
            () => configuration.GetRequiredFeatureState(FeatureNames.EmailQueueProcessing));

        Assert.That(
            exception!.Message,
            Is.EqualTo(
                "FeatureManagement:EmailQueueProcessing must explicitly specify true or false."));
    }
}
