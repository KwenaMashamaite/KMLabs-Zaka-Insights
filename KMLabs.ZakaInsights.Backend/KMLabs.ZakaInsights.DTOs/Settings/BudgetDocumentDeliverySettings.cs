namespace KMLabs.ZakaInsights.DTOs.Settings
{
    /// <summary>
    /// Defines which budget report attachments are included in automated delivery.
    /// </summary>
    public enum BudgetDocumentDeliveryReportSelection
    {
        /// <summary>Includes the calculation-based Standard report.</summary>
        Standard,

        /// <summary>Includes the reasoning-enhanced Advanced report.</summary>
        Advanced,

        /// <summary>Includes both the Standard and Advanced reports.</summary>
        Both
    }

    /// <summary>
    /// Describes the effective automated budget report delivery schedule for a user.
    /// </summary>
    /// <param name="UsesDefaultSchedule">Indicates whether the application-configured schedule is active.</param>
    /// <param name="DayOfMonth">The effective recurring calendar day.</param>
    /// <param name="RunAt">The effective local delivery time.</param>
    /// <param name="DefaultDayOfMonth">The application-configured default calendar day.</param>
    /// <param name="DefaultRunAt">The application-configured default delivery time.</param>
    /// <param name="TimeZoneId">The identifier of the time zone used to evaluate the schedule.</param>
    /// <param name="ReportSelection">The report attachments selected for automated delivery.</param>
    /// <param name="CurrentReportWillBeResent">Indicates whether the current closed-period report was rescheduled for delivery.</param>
    public sealed record BudgetDocumentDeliverySettings(
        bool UsesDefaultSchedule,
        int DayOfMonth,
        TimeOnly RunAt,
        int DefaultDayOfMonth,
        TimeOnly DefaultRunAt,
        string TimeZoneId,
        BudgetDocumentDeliveryReportSelection ReportSelection,
        bool CurrentReportWillBeResent);

    /// <summary>
    /// Contains a request to use the configured default schedule or save a user-specific override.
    /// </summary>
    /// <param name="UsesDefaultSchedule">Indicates whether any saved override should be cleared.</param>
    /// <param name="DayOfMonth">The requested recurring calendar day when an override is used.</param>
    /// <param name="RunAt">The requested local delivery time when an override is used.</param>
    /// <param name="ReportSelection">The report attachments to include in automated delivery.</param>
    public sealed record UpdateBudgetDocumentDeliverySettings(
        bool UsesDefaultSchedule,
        int? DayOfMonth,
        TimeOnly? RunAt,
        BudgetDocumentDeliveryReportSelection ReportSelection);
}
