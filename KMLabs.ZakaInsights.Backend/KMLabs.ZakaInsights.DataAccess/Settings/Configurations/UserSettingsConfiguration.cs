using KMLabs.ZakaInsights.DataAccess.Settings.Entities;
using KMLabs.ZakaInsights.Domain.Settings;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KMLabs.ZakaInsights.DataAccess.Settings.Configurations;

/// <summary>
/// Configures persisted user preferences, defaults, value conversions, and ownership lookup.
/// </summary>
public sealed class UserSettingsConfiguration : IEntityTypeConfiguration<UserSettings>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<UserSettings> builder)
    {
        builder.ToTable("UserSettings");

        builder.HasKey(settings => settings.UserId);

        builder.Property(settings => settings.UserId)
            .HasMaxLength(64);

        builder.Property(settings => settings.InternalTransferMatchingEnabled)
            .HasDefaultValue(true);

        builder.Property(settings => settings.CrossBankTransferMatchingEnabled)
            .HasDefaultValue(true);

        builder.Property(settings => settings.UnprocessedTransactionsEnabled)
            .HasDefaultValue(true);

        builder.Property(settings => settings.SpendingAnalysisPeriod)
            .HasConversion<string>()
            .HasMaxLength(32)
            .HasDefaultValue(SpendingAnalysisPeriod.PreviousMonth);

        builder.Property(settings => settings.SavingsContributionPeriod)
            .HasConversion<string>()
            .HasMaxLength(32)
            .HasDefaultValue(SavingsContributionPeriod.PreviousMonth);

        builder.Property(settings => settings.BudgetReportIncomeBreakdownEnabled)
            .HasDefaultValue(true);

        builder.Property(settings => settings.BudgetReportTransactionsBreakdownEnabled)
            .HasDefaultValue(true);

        builder.Property(settings => settings.BudgetReportSavingsBreakdownEnabled)
            .HasDefaultValue(true);

        builder.Property(settings => settings.BudgetReportAiInsightsEnabled)
            .HasDefaultValue(false);

        builder.Property(settings => settings.BudgetReportBenefitsEnabled)
            .HasDefaultValue(true);

        builder.Property(settings => settings.InterimBudgetReportsEnabled)
            .HasDefaultValue(false);

        builder.Property(settings => settings.OpenLastFinancialChat);
        builder.Property(settings => settings.FinancialToolPermissionPreferences).HasMaxLength(12_000);
        builder.Property(settings => settings.FinancialChatAutoWriteApproval).HasDefaultValue(false);
        builder.Property(settings => settings.FinancialChatBulkDecisions).HasDefaultValue(false);
        builder.Property(settings => settings.FinancialChatGeneralWebSearch).HasDefaultValue(false);
        builder.Property(settings => settings.FinancialChatInterruptOnFollowUp).HasDefaultValue(false);

        builder.Property(settings => settings.ChatDictationAutoSend)
            .HasDefaultValue(false);

        builder.Property(settings => settings.ChatContextStrategyKey)
            .HasMaxLength(32);

        builder.Property(settings => settings.ChatHistoryRetentionPeriod)
            .HasConversion<string>()
            .HasMaxLength(32)
            .HasDefaultValue(ChatHistoryRetentionPeriod.Never);

        builder.Property(settings => settings.FinancialAdvisorEnabled)
            .HasDefaultValue(false);

        builder.Property(settings => settings.ExternalResearchEnabled)
            .HasDefaultValue(false);

        builder.Property(settings => settings.ProtectedDocumentPassword)
            .HasMaxLength(2000);

        builder.Property(settings => settings.DocumentPasswordResetCodeHash)
            .HasMaxLength(128);

        builder.Property(settings => settings.BudgetDocumentDeliveryDayOfMonth);

        builder.Property(settings => settings.BudgetDocumentDeliveryTime);

        builder.Property(settings => settings.LastBudgetDocumentDeliveredPeriodEnd);

        builder.Property(settings => settings.PaySlipUploadRemindersEnabled)
            .HasDefaultValue(false);

        builder.Property(settings => settings.BudgetPeriodUpdatesEnabled)
            .HasDefaultValue(true);

        builder.Property(settings => settings.BudgetFinalizationUpdatesEnabled)
            .HasDefaultValue(true);

        builder.Property(settings => settings.GeneratedReportEmailsEnabled)
            .HasDefaultValue(true);

        builder.Property(settings => settings.PaySlipUploadReminderDayOfMonth);

        builder.Property(settings => settings.PaySlipUploadReminderTime);

        builder.Property(settings => settings.PaySlipUploadReminderFrequencyDays);

        builder.Property(settings => settings.PaySlipUploadReminderMaxTimes);

        builder.Property(settings => settings.PaySlipUploadReminderBudgetMonth);

        builder.Property(settings => settings.LastPaySlipUploadReminderSentAt);

        builder.Property(settings => settings.PaySlipUploadReminderSentCount)
            .HasDefaultValue(0);
    }
}
