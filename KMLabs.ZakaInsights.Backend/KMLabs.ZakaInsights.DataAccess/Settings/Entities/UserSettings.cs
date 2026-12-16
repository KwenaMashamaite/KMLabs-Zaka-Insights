using KMLabs.ZakaInsights.Domain.Settings;

namespace KMLabs.ZakaInsights.DataAccess.Settings.Entities;

/// <summary>
/// Stores application preferences owned by one authenticated user without coupling the settings
/// data model to the authentication data model.
/// </summary>
public sealed class UserSettings
{
    public string UserId { get; set; } = string.Empty;

    public bool InternalTransferMatchingEnabled { get; set; } = true;

    public bool CrossBankTransferMatchingEnabled { get; set; } = true;

    /// <summary>Gets or sets a value indicating whether transactions without money-in, money-out or fee values are displayed.</summary>
    public bool UnprocessedTransactionsEnabled { get; set; } = true;

    /// <summary>Gets or sets the number of completed budget periods included in spending analysis reports.</summary>
    public SpendingAnalysisPeriod SpendingAnalysisPeriod { get; set; } = SpendingAnalysisPeriod.PreviousMonth;

    /// <summary>Gets or sets the number of preceding months included in savings contribution trends.</summary>
    public SavingsContributionPeriod SavingsContributionPeriod { get; set; } = SavingsContributionPeriod.PreviousMonth;

    /// <summary>Gets or sets a value indicating whether the income breakdown is included in generated budget reports.</summary>
    public bool BudgetReportIncomeBreakdownEnabled { get; set; } = true;

    /// <summary>Gets or sets a value indicating whether transaction details are included in generated budget reports.</summary>
    public bool BudgetReportTransactionsBreakdownEnabled { get; set; } = true;

    /// <summary>Gets or sets a value indicating whether savings details are included in generated budget reports.</summary>
    public bool BudgetReportSavingsBreakdownEnabled { get; set; } = true;

    /// <summary>Gets or sets a value indicating whether AI-generated insights are included in budget reports.</summary>
    public bool BudgetReportAiInsightsEnabled { get; set; }

    /// <summary>Gets or sets a value indicating whether employer-funded benefits are included in budget reports.</summary>
    public bool BudgetReportBenefitsEnabled { get; set; } = true;

    /// <summary>Gets or sets a value indicating whether active-budget progress reports are enabled.</summary>
    public bool InterimBudgetReportsEnabled { get; set; }

    /// <summary>Gets or sets how long persistent AI conversations are retained.</summary>
    public ChatHistoryRetentionPeriod ChatHistoryRetentionPeriod { get; set; } = ChatHistoryRetentionPeriod.Never;

    /// <summary>Gets or sets the optional model-facing context strategy key.</summary>
    public string? ChatContextStrategyKey { get; set; }

    /// <summary>Gets or sets whether this account permits automatically sending chat dictations.</summary>
    public bool ChatDictationAutoSend { get; set; }

    /// <summary>Gets or sets the optional choice for opening Financial Chat.</summary>
    public bool? OpenLastFinancialChat { get; set; }

    /// <summary>Gets or sets serialized Financial Chat tool restrictions and write opt-ins for this account.</summary>
    public string? FinancialToolPermissionPreferences { get; set; }

    /// <summary>Gets or sets whether eligible Financial Chat writes may bypass manual approval.</summary>
    public bool FinancialChatAutoWriteApproval { get; set; }

    /// <summary>Gets or sets whether manual chat approvals may be reviewed as a group.</summary>
    public bool FinancialChatBulkDecisions { get; set; }

    /// <summary>Gets or sets whether the owner enabled public-only search in interactive Financial Chat.</summary>
    public bool FinancialChatGeneralWebSearch { get; set; }

    /// <summary>Gets or sets whether a follow-up interrupts the current Financial Chat response.</summary>
    public bool FinancialChatInterruptOnFollowUp { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the user permits AI-generated financial guidance.
    /// </summary>
    public bool FinancialAdvisorEnabled { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether public web research is permitted for AI conversations.
    /// </summary>
    public bool ExternalResearchEnabled { get; set; }

    public string? ProtectedDocumentPassword { get; set; }

    public string? DocumentPasswordResetCodeHash { get; set; }

    public DateTime? DocumentPasswordResetCodeExpiresAt { get; set; }

    /// <summary>Gets or sets the user's recurring delivery day override.</summary>
    public int? BudgetDocumentDeliveryDayOfMonth { get; set; }

    /// <summary>Gets or sets the user's local delivery time override.</summary>
    public TimeOnly? BudgetDocumentDeliveryTime { get; set; }

    /// <summary>Gets or sets the closing timestamp of the last automatically delivered budget period.</summary>
    public DateTime? LastBudgetDocumentDeliveredPeriodEnd { get; set; }

    /// <summary>Gets or sets a value indicating whether payslip and budget setup reminders are enabled.</summary>
    public bool PaySlipUploadRemindersEnabled { get; set; }

    /// <summary>Gets or sets a value indicating whether budget period update emails are enabled.</summary>
    public bool BudgetPeriodUpdatesEnabled { get; set; } = true;

    /// <summary>Gets or sets a value indicating whether budget finalization confirmation emails are enabled.</summary>
    public bool BudgetFinalizationUpdatesEnabled { get; set; } = true;

    /// <summary>Gets or sets a value indicating whether automatically generated report emails are enabled.</summary>
    public bool GeneratedReportEmailsEnabled { get; set; } = true;

    /// <summary>Gets or sets the user's reminder calendar day.</summary>
    public int? PaySlipUploadReminderDayOfMonth { get; set; }

    /// <summary>Gets or sets the user's local reminder time.</summary>
    public TimeOnly? PaySlipUploadReminderTime { get; set; }

    /// <summary>Gets or sets how many days to wait between reminder attempts.</summary>
    public int? PaySlipUploadReminderFrequencyDays { get; set; }

    /// <summary>Gets or sets the maximum reminder attempts for a missing budget period.</summary>
    public int? PaySlipUploadReminderMaxTimes { get; set; }

    /// <summary>Gets or sets the budget month currently being reminded about.</summary>
    public DateTime? PaySlipUploadReminderBudgetMonth { get; set; }

    /// <summary>Gets or sets the last reminder send timestamp.</summary>
    public DateTime? LastPaySlipUploadReminderSentAt { get; set; }

    /// <summary>Gets or sets how many reminders were sent for the current missing budget period.</summary>
    public int PaySlipUploadReminderSentCount { get; set; }

    public DateTime UpdatedAt { get; set; }
}
