namespace KMLabs.ZakaInsights.Api.Models;

/// <summary>Resolves an inclusive local calendar range to a half-open UTC query window.</summary>
internal static class ChatHistoryLocalDateRange
{
    /// <summary>Validates the chosen range and resolves its boundaries using the stated time zone.</summary>
    /// <param name="first">The inclusive first calendar date.</param>
    /// <param name="last">The inclusive last calendar date.</param>
    /// <param name="zoneId">The displayed and confirmed time-zone identifier.</param>
    /// <param name="start">The inclusive UTC boundary on success.</param>
    /// <param name="end">The exclusive UTC boundary on success.</param>
    /// <returns>Whether the dates and time zone describe a valid interval.</returns>
    public static bool TryResolve(DateOnly first, DateOnly last, string? zoneId, out DateTime start, out DateTime end)
    {
        start = end = default;
        if (first.Year < 2 || last.Year > 9998 || first > last || string.IsNullOrWhiteSpace(zoneId) ||
            zoneId.Length > 100 || !TimeZoneInfo.TryFindSystemTimeZoneById(zoneId, out var zone))
        {
            return false;
        }

        start = FirstInstant(first, zone);
        end = FirstInstant(last.AddDays(1), zone);
        return end >= start;
    }

    private static DateTime FirstInstant(DateOnly day, TimeZoneInfo zone)
    {
        var boundary = day.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified);
        while (zone.IsInvalidTime(boundary))
        {
            boundary = boundary.AddMinutes(1);
        }

        if (zone.IsAmbiguousTime(boundary))
        {
            return new DateTimeOffset(boundary, zone.GetAmbiguousTimeOffsets(boundary).Max()).UtcDateTime;
        }

        return TimeZoneInfo.ConvertTimeToUtc(boundary, zone);
    }
}
