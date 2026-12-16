namespace KMLabs.ZakaInsights.Agents.Models;

/// <summary>
/// Describes the current date and time in the requested zone, or explains why that zone is unavailable.
/// </summary>
/// <param name="LocalDate">The current local calendar date, when the zone is available.</param>
/// <param name="LocalDateTime">The current local date and time, including its UTC offset.</param>
/// <param name="DayOfWeek">The local day of the week.</param>
/// <param name="TimeZoneId">The effective time-zone identifier.</param>
/// <param name="TimeZoneSource">How the effective zone was selected, or why it could not be resolved.</param>
/// <param name="Error">The user-safe reason an explicitly requested zone is unavailable.</param>
public sealed record CurrentDateTimeResult(
    DateOnly? LocalDate,
    DateTimeOffset? LocalDateTime,
    string? DayOfWeek,
    string? TimeZoneId,
    string TimeZoneSource,
    string? Error);
