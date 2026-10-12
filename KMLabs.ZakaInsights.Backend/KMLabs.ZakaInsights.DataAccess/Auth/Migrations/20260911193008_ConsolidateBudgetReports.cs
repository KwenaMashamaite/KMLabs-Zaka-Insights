using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KMLabs.ZakaInsights.DataAccess.Auth.Migrations
{
    /// <inheritdoc />
    public partial class ConsolidateBudgetReports : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "BudgetReportAiInsightsEnabled",
                schema: "auth",
                table: "UserSettings",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.Sql(
                """
                UPDATE auth."UserSettings"
                SET "BudgetReportAiInsightsEnabled" = TRUE
                WHERE "BudgetDocumentDeliveryReportSelection" IN (1, 2);
                """);

            migrationBuilder.DropColumn(
                name: "BudgetDocumentDeliveryReportSelection",
                schema: "auth",
                table: "UserSettings");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "BudgetDocumentDeliveryReportSelection",
                schema: "auth",
                table: "UserSettings",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.Sql(
                """
                UPDATE auth."UserSettings"
                SET "BudgetDocumentDeliveryReportSelection" = 1
                WHERE "BudgetReportAiInsightsEnabled" = TRUE;
                """);

            migrationBuilder.DropColumn(
                name: "BudgetReportAiInsightsEnabled",
                schema: "auth",
                table: "UserSettings");
        }
    }
}
