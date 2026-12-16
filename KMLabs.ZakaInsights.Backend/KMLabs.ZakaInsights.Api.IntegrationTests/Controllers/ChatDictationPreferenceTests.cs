using KMLabs.ZakaInsights.Agents.Interfaces;
using KMLabs.ZakaInsights.Api.Controllers;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.DTOs.Agent;
using KMLabs.ZakaInsights.DTOs.Settings;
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

    [TestCase(true, "send", true)]
    [TestCase(true, "review", false)]
    [TestCase(true, "unknown", null)]
    [TestCase(false, "send", null)]
    public async Task Update_ValidatesPolicyAndChangesOnlyTheRequestedMode(bool available, string mode, bool? saved)
    {
        var provider = Substitute.For<IChatDictationProvider>();
        provider.IsAvailable.Returns(available);
        var settings = Substitute.For<IUserSettingsService>();
        var controller = new ChatDictationSettingsController(settings, provider);

        var result = await controller.Update(new UpdateChatDictationSettingsRequest { Mode = mode }, CancellationToken.None);

        if (saved is not { } expected)
        {
            Assert.That(result, Is.TypeOf<BadRequestObjectResult>());
            await settings.DidNotReceive().UpdateChatDictationAutoSendAsync(Arg.Any<bool>(), Arg.Any<CancellationToken>());
            return;
        }

        Assert.That(result, Is.TypeOf<OkObjectResult>());
        await settings.Received(1).UpdateChatDictationAutoSendAsync(expected, Arg.Any<CancellationToken>());
    }
}
