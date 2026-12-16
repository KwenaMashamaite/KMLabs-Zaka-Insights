using System.Net;
using System.Net.Http.Json;
using KMLabs.ZakaInsights.Api.IntegrationTests.Support;
using KMLabs.ZakaInsights.DTOs.Agent;
using NSubstitute;

namespace KMLabs.ZakaInsights.Api.IntegrationTests.Controllers;

[TestFixture]
internal sealed class AgentChatHistoryRangeIntegrationTests : AuthenticatedIntegrationTestBase
{
    private const string Path = "/api/agent/sessions/delete-range";
    private static readonly DateOnly SpringClockChange = new(2026, 3, 8);

    [Test]
    public async Task DeleteRange_WithoutToken_IsUnauthorized()
    {
        using var response = await Client.PostAsJsonAsync(Path, Request(true));
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [TestCase(0)]
    [TestCase(2)]
    public async Task DeleteRange_ConfirmedDay_UsesOwnedHalfOpenDstRangeAndReturnsCount(int count)
    {
        Factory.ChatHistoryService.PersistentStorageEnabled.Returns(true);
        var start = new DateTime(2026, 3, 8, 8, 0, 0, DateTimeKind.Utc);
        var end = new DateTime(2026, 3, 9, 7, 0, 0, DateTimeKind.Utc);
        Factory.ChatHistoryService.DeleteByActivityRangeAsync(Arg.Any<string>(), start, end, Arg.Any<CancellationToken>())
            .Returns(count);

        using var request = AuthorizedRequest(HttpMethod.Post, Path, Request(true));
        using var response = await Client.SendAsync(request);
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That((await response.Content.ReadFromJsonAsync<DeleteChatHistoryRangeResult>())?.DeletedCount, Is.EqualTo(count));
        await Factory.ChatHistoryService.Received(1)
            .DeleteByActivityRangeAsync(Arg.Is<string>(owner => !string.IsNullOrWhiteSpace(owner)), start, end, Arg.Any<CancellationToken>());
    }

    [TestCase(true, false, "America/Los_Angeles", 0, HttpStatusCode.BadRequest)]
    [TestCase(true, true, "Not/A/RealZone", 0, HttpStatusCode.BadRequest)]
    [TestCase(true, true, "UTC", -1, HttpStatusCode.BadRequest)]
    [TestCase(false, true, "UTC", 0, HttpStatusCode.Conflict)]
    public async Task DeleteRange_InvalidOrUnavailable_NeverDeletes(
        bool enabled, bool confirmed, string zone, int endOffset, HttpStatusCode expected)
    {
        Factory.ChatHistoryService.PersistentStorageEnabled.Returns(enabled);
        using var request = AuthorizedRequest(HttpMethod.Post, Path, new DeleteChatHistoryRangeRequest
        {
            StartDate = SpringClockChange,
            EndDate = SpringClockChange.AddDays(endOffset),
            TimeZoneId = zone,
            Confirmed = confirmed
        });
        using var response = await Client.SendAsync(request);
        Assert.That(response.StatusCode, Is.EqualTo(expected));
        await Factory.ChatHistoryService.DidNotReceive()
            .DeleteByActivityRangeAsync(Arg.Any<string>(), Arg.Any<DateTime>(), Arg.Any<DateTime>(), Arg.Any<CancellationToken>());
    }

    private static DeleteChatHistoryRangeRequest Request(bool confirmed)
    {
        return new DeleteChatHistoryRangeRequest
        {
            StartDate = SpringClockChange,
            EndDate = SpringClockChange,
            TimeZoneId = "America/Los_Angeles",
            Confirmed = confirmed
        };
    }
}
