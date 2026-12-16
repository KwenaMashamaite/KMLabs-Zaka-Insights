using KMLabs.ZakaInsights.Agents.Interfaces;
using KMLabs.ZakaInsights.Api.Controllers;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.DTOs.Agent;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace KMLabs.ZakaInsights.Api.IntegrationTests.Controllers;

/// <summary>Verifies the persisted dictation setting and the effective capability gate.</summary>
public sealed class ChatDictationPreferenceTests
{
    [TestCase(false, false, false)]
    [TestCase(false, true, false)]
    [TestCase(true, false, false)]
    [TestCase(true, true, true)]
    public async Task GetCapabilities_OptInAndProviderAvailability_ReportsOnlyEffectiveAutoSend(
        bool providerAvailable, bool savedOptIn, bool expected)
    {
        var provider = Substitute.For<IChatDictationProvider>();
        provider.IsAvailable.Returns(providerAvailable);
        var settings = Substitute.For<IUserSettingsService>();
        settings.IsChatDictationAutoSendEnabledAsync().Returns(savedOptIn);
        var controller = new ChatDictationController(provider, NullLogger<ChatDictationController>.Instance);

        var result = await controller.GetCapabilities(settings, CancellationToken.None);

        var state = (result.Result as OkObjectResult)?.Value as ChatDictationCapabilities;
        Assert.Multiple(() =>
        {
            Assert.That(state?.Enabled, Is.EqualTo(providerAvailable));
            Assert.That(state?.AutoSend, Is.EqualTo(expected));
        });
    }
}
