namespace KMLabs.ZakaInsights.DTOs.Settings
{
    /// <summary>
    /// Defines which optional email notifications a user receives.
    /// </summary>
    /// <param name="PaySlipUploadRemindersEnabled">Indicates whether payslip and budget setup reminders are enabled.</param>
    /// <param name="BudgetPeriodUpdatesEnabled">Indicates whether newly created budget period notifications are enabled.</param>
    /// <param name="BudgetFinalizationUpdatesEnabled">Indicates whether budget finalization confirmation emails are enabled.</param>
    /// <param name="GeneratedReportEmailsEnabled">Indicates whether automatically generated budget reports are delivered by email.</param>
    public sealed record NotificationSettings(
        bool PaySlipUploadRemindersEnabled,
        bool BudgetPeriodUpdatesEnabled,
        bool BudgetFinalizationUpdatesEnabled,
        bool GeneratedReportEmailsEnabled);

    /// <summary>
    /// Contains the optional email notification preferences to save for a user.
    /// </summary>
    /// <param name="PaySlipUploadRemindersEnabled">Indicates whether payslip and budget setup reminders are enabled.</param>
    /// <param name="BudgetPeriodUpdatesEnabled">Indicates whether newly created budget period notifications are enabled.</param>
    /// <param name="BudgetFinalizationUpdatesEnabled">Indicates whether budget finalization confirmation emails are enabled.</param>
    /// <param name="GeneratedReportEmailsEnabled">Indicates whether automatically generated budget reports are delivered by email.</param>
    public sealed record UpdateNotificationSettingsRequest(
        bool PaySlipUploadRemindersEnabled,
        bool BudgetPeriodUpdatesEnabled,
        bool BudgetFinalizationUpdatesEnabled,
        bool GeneratedReportEmailsEnabled);
}
