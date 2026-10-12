using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KMLabs.ZakaInsights.DataAccess.Settings.Migrations
{
    /// <inheritdoc />
    public partial class CreateSettingsStore : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "settings");

            migrationBuilder.CreateTable(
                name: "UserSettings",
                schema: "settings",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    InternalTransferMatchingEnabled = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    CrossBankTransferMatchingEnabled = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    UnprocessedTransactionsEnabled = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    SpendingAnalysisPeriod = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false, defaultValue: "PreviousMonth"),
                    SavingsContributionPeriod = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false, defaultValue: "PreviousMonth"),
                    BudgetReportIncomeBreakdownEnabled = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    BudgetReportTransactionsBreakdownEnabled = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    BudgetReportSavingsBreakdownEnabled = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    BudgetReportAiInsightsEnabled = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    BudgetReportBenefitsEnabled = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    ChatHistoryRetentionPeriod = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false, defaultValue: "Never"),
                    FinancialAdvisorEnabled = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    ProtectedDocumentPassword = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    DocumentPasswordResetCodeHash = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    DocumentPasswordResetCodeExpiresAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    BudgetDocumentDeliveryDayOfMonth = table.Column<int>(type: "integer", nullable: true),
                    BudgetDocumentDeliveryTime = table.Column<TimeOnly>(type: "time without time zone", nullable: true),
                    LastBudgetDocumentDeliveredPeriodEnd = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    PaySlipUploadRemindersEnabled = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    BudgetPeriodUpdatesEnabled = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    BudgetFinalizationUpdatesEnabled = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    GeneratedReportEmailsEnabled = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    PaySlipUploadReminderDayOfMonth = table.Column<int>(type: "integer", nullable: true),
                    PaySlipUploadReminderTime = table.Column<TimeOnly>(type: "time without time zone", nullable: true),
                    PaySlipUploadReminderFrequencyDays = table.Column<int>(type: "integer", nullable: true),
                    PaySlipUploadReminderMaxTimes = table.Column<int>(type: "integer", nullable: true),
                    PaySlipUploadReminderBudgetMonth = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LastPaySlipUploadReminderSentAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    PaySlipUploadReminderSentCount = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserSettings", x => x.UserId);
                });

        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "UserSettings",
                schema: "settings");
        }
    }
}
