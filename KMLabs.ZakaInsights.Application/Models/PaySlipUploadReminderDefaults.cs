namespace KMLabs.ZakaInsights.Application.Models
{
    /// <summary>
    /// Defines the configured fallback schedule for payslip and budget setup reminders.
    /// </summary>
    /// <param name="DayOfMonth">The default calendar day to send the reminder.</param>
    /// <param name="RunAt">The default local time to send the reminder.</param>
    /// <param name="FrequencyDays">The default number of days between reminder attempts.</param>
    /// <param name="MaxTimes">The default maximum reminder attempts per missing budget period.</param>
    /// <param name="TimeZone">The time zone used to evaluate reminder schedules.</param>
    public sealed record PaySlipUploadReminderDefaults(
        int DayOfMonth,
        TimeOnly RunAt,
        int FrequencyDays,
        int MaxTimes,
        TimeZoneInfo TimeZone);
}
