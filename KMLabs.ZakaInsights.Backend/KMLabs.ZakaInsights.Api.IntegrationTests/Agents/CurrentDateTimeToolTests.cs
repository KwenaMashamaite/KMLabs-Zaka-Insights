using KMLabs.ZakaInsights.Agents.Tools;
using Microsoft.Extensions.AI;
using NSubstitute;
using NUnit.Framework;
using System.Text.Json;

namespace KMLabs.ZakaInsights.Api.IntegrationTests.Agents;

/// <summary>
/// Verifies the live clock through the same function contract used by Financial Chat.
/// </summary>
public sealed class CurrentDateTimeToolTests
{
    [Test]
    public async Task InvokeAsync_JohannesburgCrossesYearBoundary_ReturnsLocalCalendarDate()
    {
        var result = await InvokeAsync(
            new DateTimeOffset(2026, 12, 31, 22, 15, 0, TimeSpan.Zero),
            "Africa/Johannesburg");

        Assert.Multiple(() =>
        {
            Assert.That(result.GetProperty("localDate").GetString(), Is.EqualTo("2027-01-01"));
            Assert.That(result.GetProperty("localDateTime").GetDateTimeOffset().Offset, Is.EqualTo(TimeSpan.FromHours(2)));
            Assert.That(result.GetProperty("dayOfWeek").GetString(), Is.EqualTo("Friday"));
            Assert.That(result.GetProperty("timeZoneId").GetString(), Is.EqualTo("Africa/Johannesburg"));
            Assert.That(result.GetProperty("timeZoneSource").GetString(), Is.EqualTo("UserConfirmed"));
        });
    }

    [TestCase(1, -5)]
    [TestCase(7, -4)]
    public async Task InvokeAsync_NewYorkSeasonalOffset_UsesTimeZoneRules(int month, int offsetHours)
    {
        var result = await InvokeAsync(
            new DateTimeOffset(2026, month, 15, 16, 0, 0, TimeSpan.Zero),
            "America/New_York");

        Assert.That(result.GetProperty("localDateTime").GetDateTimeOffset().Offset,
            Is.EqualTo(TimeSpan.FromHours(offsetHours)));
    }

    [Test]
    public async Task InvokeAsync_NoZone_ReturnsIdentifiedUtcFallback()
    {
        var result = await InvokeAsync(new DateTimeOffset(2026, 12, 31, 22, 15, 0, TimeSpan.Zero));

        Assert.Multiple(() =>
        {
            Assert.That(result.GetProperty("localDate").GetString(), Is.EqualTo("2026-12-31"));
            Assert.That(result.GetProperty("localDateTime").GetDateTimeOffset().Offset, Is.EqualTo(TimeSpan.Zero));
            Assert.That(result.GetProperty("timeZoneSource").GetString(), Is.EqualTo("UtcFallback"));
        });
    }

    [Test]
    public async Task InvokeAsync_UnknownZone_DoesNotReturnAnAssumedDate()
    {
        var result = await InvokeAsync(DateTimeOffset.UnixEpoch, "Not/A_Real_Zone");

        Assert.Multiple(() =>
        {
            Assert.That(!result.TryGetProperty("localDate", out var date) || date.ValueKind == JsonValueKind.Null,
                Is.True);
            Assert.That(result.GetProperty("timeZoneSource").GetString(), Is.EqualTo("Unavailable"));
            Assert.That(result.GetProperty("error").GetString(), Does.Contain("requested time zone is unavailable"));
        });
    }

    [Test]
    public void InvokeAsync_CancelledRequest_StopsBeforeReadingClock()
    {
        var clock = Substitute.For<TimeProvider>();
        var tool = new CurrentDateTimeTool(clock).Create();
        using var source = new CancellationTokenSource();
        source.Cancel();

        Assert.CatchAsync<OperationCanceledException>(async () =>
            await tool.InvokeAsync(new AIFunctionArguments(), source.Token));
        clock.DidNotReceive().GetUtcNow();
    }

    private static async Task<JsonElement> InvokeAsync(DateTimeOffset instant, string? timeZoneId = null)
    {
        var clock = Substitute.For<TimeProvider>();
        clock.GetUtcNow().Returns(instant);
        var tool = new CurrentDateTimeTool(clock).Create();
        var arguments = new AIFunctionArguments();
        if (timeZoneId is not null)
        {
            arguments["timeZoneId"] = timeZoneId;
        }

        Assert.That(tool.Name, Is.EqualTo("GetCurrentDateTime"));
        var result = await tool.InvokeAsync(arguments);
        return result is JsonElement json
            ? json
            : JsonSerializer.SerializeToElement(result, new JsonSerializerOptions(JsonSerializerDefaults.Web));
    }
}
