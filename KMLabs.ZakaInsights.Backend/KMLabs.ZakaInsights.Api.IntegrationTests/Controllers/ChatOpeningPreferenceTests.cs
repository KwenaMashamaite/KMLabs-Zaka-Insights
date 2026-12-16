using KMLabs.ZakaInsights.Agents.Interfaces;
using KMLabs.ZakaInsights.Api.Controllers;
using KMLabs.ZakaInsights.Api.Models;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.DTOs.Settings;
using Microsoft.AspNetCore.Mvc;
using NSubstitute;

namespace KMLabs.ZakaInsights.Api.IntegrationTests.Controllers;

/// <summary>Verifies existing-user compatibility and the isolated startup preference update.</summary>
public sealed class ChatOpeningPreferenceTests
{
    [TestCase(null, "default")]
    [TestCase(false, "new")]
    [TestCase(true, "last")]
    public async Task Get_SavedOrMissingChoice_ReportsTheAccountPreferenceEvenWithoutHistory(bool? saved, string mode)
    {
        var settings = Substitute.For<IUserSettingsService>();
        settings.GetOpenLastChatAsync().Returns(saved);
        var history = Substitute.For<IChatHistoryService>();
        history.PersistentStorageEnabled.Returns(false);
        var controller = new ChatOpeningSettingsController(settings, history);

        var result = await controller.Get(CancellationToken.None);
        var envelope = (result as OkObjectResult)?.Value as ApiResponse<ChatOpeningSettings>;
        Assert.Multiple(() =>
        {
            Assert.That(envelope?.Data?.Mode, Is.EqualTo(mode));
            Assert.That(envelope?.Data?.PersistentHistoryEnabled, Is.False);
        });
    }

    [TestCase("new", false)]
    [TestCase("last", true)]
    [TestCase("default", null)]
    [TestCase("invalid", null)]
    public async Task Update_OnlySupportedExplicitModes_ArePersisted(string mode, bool? expected)
    {
        var settings = Substitute.For<IUserSettingsService>();
        var history = Substitute.For<IChatHistoryService>();
        var controller = new ChatOpeningSettingsController(settings, history);

        var result = await controller.Update(new UpdateChatOpeningSettingsRequest { Mode = mode }, CancellationToken.None);

        if (expected is { } selection)
        {
            Assert.That(result, Is.TypeOf<OkObjectResult>());
            await settings.Received(1).UpdateOpenLastChatAsync(selection, Arg.Any<CancellationToken>());
        }
        else
        {
            Assert.That(result, Is.TypeOf<BadRequestObjectResult>());
            await settings.DidNotReceive().UpdateOpenLastChatAsync(Arg.Any<bool>(), Arg.Any<CancellationToken>());
        }
    }
}
