namespace KMLabs.ZakaInsights.DTOs.Settings
{
    /// <summary>
    /// Represents the effective payslip and budget setup reminder settings for a user.
    /// </summary>
    public sealed record PaySlipUploadReminderSettings(
        bool Enabled,
        int DayOfMonth,
        TimeOnly RunAt,
        int FrequencyDays,
        int MaxTimes,
        int DefaultDayOfMonth,
        TimeOnly DefaultRunAt,
        int DefaultFrequencyDays,
        int DefaultMaxTimes,
        string TimeZoneId);

    /// <summary>
    /// Represents a request to update payslip and budget setup reminder settings.
    /// </summary>
    public sealed record UpdatePaySlipUploadReminderSettings(
        bool Enabled,
        int? DayOfMonth,
        TimeOnly? RunAt,
        int? FrequencyDays,
        int? MaxTimes);
}
