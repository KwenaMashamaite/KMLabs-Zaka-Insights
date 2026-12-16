using KMLabs.ZakaInsights.Agents.Models;
using Microsoft.Extensions.AI;
using System.ComponentModel;

namespace KMLabs.ZakaInsights.Agents.Tools;

/// <summary>
/// Supplies a read-only live system clock that never reads or modifies financial data.
/// </summary>
public sealed class CurrentDateTimeTool
{
    private readonly TimeProvider _timeProvider;

    /// <summary>
    /// Creates the clock tool using the application's injectable time source.
    /// </summary>
    /// <param name="timeProvider">The source of the current UTC instant.</param>
    public CurrentDateTimeTool(TimeProvider timeProvider)
    {
        _timeProvider = timeProvider;
    }

    /// <summary>
    /// Builds the live clock function exposed to the interactive coordinator.
    /// </summary>
    /// <returns>The named current-date-and-time system function.</returns>
    public AIFunction Create()
    {
        return AIFunctionFactory.Create(GetCurrentDateTime, "GetCurrentDateTime");
    }

    [Description("Gets the actual current date, time, day, and UTC offset in an explicitly requested time zone, or in UTC when no confirmed zone was supplied. Call this before resolving relative financial periods.")]
    private CurrentDateTimeResult GetCurrentDateTime(
        [Description("An IANA or Windows time-zone identifier explicitly provided or confirmed by the user, such as Africa/Johannesburg. Omit this rather than inferring a zone.")]
        string? timeZoneId = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var hasRequestedZone = !string.IsNullOrWhiteSpace(timeZoneId);
        var zone = TimeZoneInfo.Utc;
        var requestedZoneId = timeZoneId?.Trim();
        if (hasRequestedZone)
        {
            if (!TimeZoneInfo.TryFindSystemTimeZoneById(requestedZoneId!, out var requestedZone))
            {
                return new CurrentDateTimeResult(
                    null,
                    null,
                    null,
                    null,
                    "Unavailable",
                    "The requested time zone is unavailable. Ask for a valid time zone, such as Africa/Johannesburg.");
            }

            zone = requestedZone;
        }

        var local = TimeZoneInfo.ConvertTime(_timeProvider.GetUtcNow(), zone);
        return new CurrentDateTimeResult(
            DateOnly.FromDateTime(local.DateTime),
            local,
            local.DayOfWeek.ToString(),
            zone.Id,
            hasRequestedZone ? "UserConfirmed" : "UtcFallback",
            null);
    }
}
