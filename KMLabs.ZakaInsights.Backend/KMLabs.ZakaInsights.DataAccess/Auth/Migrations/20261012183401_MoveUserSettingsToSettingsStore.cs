using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KMLabs.ZakaInsights.DataAccess.Auth.Migrations
{
    /// <inheritdoc />
    public partial class MoveUserSettingsToSettingsStore : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                INSERT INTO settings."UserSettings" (
                    "UserId",
                    "InternalTransferMatchingEnabled",
                    "CrossBankTransferMatchingEnabled",
                    "UnprocessedTransactionsEnabled",
                    "SpendingAnalysisPeriod",
                    "SavingsContributionPeriod",
                    "BudgetReportIncomeBreakdownEnabled",
                    "BudgetReportTransactionsBreakdownEnabled",
                    "BudgetReportSavingsBreakdownEnabled",
                    "BudgetReportAiInsightsEnabled",
                    "BudgetReportBenefitsEnabled",
                    "ChatHistoryRetentionPeriod",
                    "FinancialAdvisorEnabled",
                    "ProtectedDocumentPassword",
                    "DocumentPasswordResetCodeHash",
                    "DocumentPasswordResetCodeExpiresAt",
                    "BudgetDocumentDeliveryDayOfMonth",
                    "BudgetDocumentDeliveryTime",
                    "LastBudgetDocumentDeliveredPeriodEnd",
                    "PaySlipUploadRemindersEnabled",
                    "BudgetPeriodUpdatesEnabled",
                    "BudgetFinalizationUpdatesEnabled",
                    "GeneratedReportEmailsEnabled",
                    "PaySlipUploadReminderDayOfMonth",
                    "PaySlipUploadReminderTime",
                    "PaySlipUploadReminderFrequencyDays",
                    "PaySlipUploadReminderMaxTimes",
                    "PaySlipUploadReminderBudgetMonth",
                    "LastPaySlipUploadReminderSentAt",
                    "PaySlipUploadReminderSentCount",
                    "UpdatedAt")
                SELECT
                    "UserId",
                    "InternalTransferMatchingEnabled",
                    "CrossBankTransferMatchingEnabled",
                    "UnprocessedTransactionsEnabled",
                    "SpendingAnalysisPeriod",
                    "SavingsContributionPeriod",
                    "BudgetReportIncomeBreakdownEnabled",
                    "BudgetReportTransactionsBreakdownEnabled",
                    "BudgetReportSavingsBreakdownEnabled",
                    "BudgetReportAiInsightsEnabled",
                    "BudgetReportBenefitsEnabled",
                    "ChatHistoryRetentionPeriod",
                    "FinancialAdvisorEnabled",
                    "ProtectedDocumentPassword",
                    "DocumentPasswordResetCodeHash",
                    "DocumentPasswordResetCodeExpiresAt",
                    "BudgetDocumentDeliveryDayOfMonth",
                    "BudgetDocumentDeliveryTime",
                    "LastBudgetDocumentDeliveredPeriodEnd",
                    "PaySlipUploadRemindersEnabled",
                    "BudgetPeriodUpdatesEnabled",
                    "BudgetFinalizationUpdatesEnabled",
                    "GeneratedReportEmailsEnabled",
                    "PaySlipUploadReminderDayOfMonth",
                    "PaySlipUploadReminderTime",
                    "PaySlipUploadReminderFrequencyDays",
                    "PaySlipUploadReminderMaxTimes",
                    "PaySlipUploadReminderBudgetMonth",
                    "LastPaySlipUploadReminderSentAt",
                    "PaySlipUploadReminderSentCount",
                    "UpdatedAt"
                FROM auth."UserSettings"
                ON CONFLICT ("UserId") DO UPDATE SET
                    "InternalTransferMatchingEnabled" = EXCLUDED."InternalTransferMatchingEnabled",
                    "CrossBankTransferMatchingEnabled" = EXCLUDED."CrossBankTransferMatchingEnabled",
                    "UnprocessedTransactionsEnabled" = EXCLUDED."UnprocessedTransactionsEnabled",
                    "SpendingAnalysisPeriod" = EXCLUDED."SpendingAnalysisPeriod",
                    "SavingsContributionPeriod" = EXCLUDED."SavingsContributionPeriod",
                    "BudgetReportIncomeBreakdownEnabled" = EXCLUDED."BudgetReportIncomeBreakdownEnabled",
                    "BudgetReportTransactionsBreakdownEnabled" = EXCLUDED."BudgetReportTransactionsBreakdownEnabled",
                    "BudgetReportSavingsBreakdownEnabled" = EXCLUDED."BudgetReportSavingsBreakdownEnabled",
                    "BudgetReportAiInsightsEnabled" = EXCLUDED."BudgetReportAiInsightsEnabled",
                    "BudgetReportBenefitsEnabled" = EXCLUDED."BudgetReportBenefitsEnabled",
                    "ChatHistoryRetentionPeriod" = EXCLUDED."ChatHistoryRetentionPeriod",
                    "FinancialAdvisorEnabled" = EXCLUDED."FinancialAdvisorEnabled",
                    "ProtectedDocumentPassword" = EXCLUDED."ProtectedDocumentPassword",
                    "DocumentPasswordResetCodeHash" = EXCLUDED."DocumentPasswordResetCodeHash",
                    "DocumentPasswordResetCodeExpiresAt" = EXCLUDED."DocumentPasswordResetCodeExpiresAt",
                    "BudgetDocumentDeliveryDayOfMonth" = EXCLUDED."BudgetDocumentDeliveryDayOfMonth",
                    "BudgetDocumentDeliveryTime" = EXCLUDED."BudgetDocumentDeliveryTime",
                    "LastBudgetDocumentDeliveredPeriodEnd" = EXCLUDED."LastBudgetDocumentDeliveredPeriodEnd",
                    "PaySlipUploadRemindersEnabled" = EXCLUDED."PaySlipUploadRemindersEnabled",
                    "BudgetPeriodUpdatesEnabled" = EXCLUDED."BudgetPeriodUpdatesEnabled",
                    "BudgetFinalizationUpdatesEnabled" = EXCLUDED."BudgetFinalizationUpdatesEnabled",
                    "GeneratedReportEmailsEnabled" = EXCLUDED."GeneratedReportEmailsEnabled",
                    "PaySlipUploadReminderDayOfMonth" = EXCLUDED."PaySlipUploadReminderDayOfMonth",
                    "PaySlipUploadReminderTime" = EXCLUDED."PaySlipUploadReminderTime",
                    "PaySlipUploadReminderFrequencyDays" = EXCLUDED."PaySlipUploadReminderFrequencyDays",
                    "PaySlipUploadReminderMaxTimes" = EXCLUDED."PaySlipUploadReminderMaxTimes",
                    "PaySlipUploadReminderBudgetMonth" = EXCLUDED."PaySlipUploadReminderBudgetMonth",
                    "LastPaySlipUploadReminderSentAt" = EXCLUDED."LastPaySlipUploadReminderSentAt",
                    "PaySlipUploadReminderSentCount" = EXCLUDED."PaySlipUploadReminderSentCount",
                    "UpdatedAt" = EXCLUDED."UpdatedAt";
                """);

            migrationBuilder.DropTable(
                name: "UserSettings",
                schema: "auth");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "UserSettings",
                schema: "auth",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    BudgetDocumentDeliveryDayOfMonth = table.Column<int>(type: "integer", nullable: true),
                    BudgetDocumentDeliveryTime = table.Column<TimeOnly>(type: "time without time zone", nullable: true),
                    BudgetFinalizationUpdatesEnabled = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    BudgetPeriodUpdatesEnabled = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    BudgetReportAiInsightsEnabled = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    BudgetReportBenefitsEnabled = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    BudgetReportIncomeBreakdownEnabled = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    BudgetReportSavingsBreakdownEnabled = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    BudgetReportTransactionsBreakdownEnabled = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    ChatHistoryRetentionPeriod = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false, defaultValue: "Never"),
                    CrossBankTransferMatchingEnabled = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    DocumentPasswordResetCodeExpiresAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    DocumentPasswordResetCodeHash = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    FinancialAdvisorEnabled = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    GeneratedReportEmailsEnabled = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    InternalTransferMatchingEnabled = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    LastBudgetDocumentDeliveredPeriodEnd = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LastPaySlipUploadReminderSentAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    PaySlipUploadReminderBudgetMonth = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    PaySlipUploadReminderDayOfMonth = table.Column<int>(type: "integer", nullable: true),
                    PaySlipUploadReminderFrequencyDays = table.Column<int>(type: "integer", nullable: true),
                    PaySlipUploadReminderMaxTimes = table.Column<int>(type: "integer", nullable: true),
                    PaySlipUploadReminderSentCount = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    PaySlipUploadReminderTime = table.Column<TimeOnly>(type: "time without time zone", nullable: true),
                    PaySlipUploadRemindersEnabled = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    ProtectedDocumentPassword = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    SavingsContributionPeriod = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false, defaultValue: "PreviousMonth"),
                    SpendingAnalysisPeriod = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false, defaultValue: "PreviousMonth"),
                    UnprocessedTransactionsEnabled = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserSettings", x => x.UserId);
                    table.ForeignKey(
                        name: "FK_UserSettings_Users_UserId",
                        column: x => x.UserId,
                        principalSchema: "auth",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });
        }
    }
}
