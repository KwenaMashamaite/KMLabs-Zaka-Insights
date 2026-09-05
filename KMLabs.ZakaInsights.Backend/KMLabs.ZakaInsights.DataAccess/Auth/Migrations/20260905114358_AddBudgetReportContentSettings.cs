using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KMLabs.ZakaInsights.DataAccess.Auth.Migrations
{
    /// <inheritdoc />
    public partial class AddBudgetReportContentSettings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "BudgetReportIncomeBreakdownEnabled",
                schema: "auth",
                table: "UserSettings",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<bool>(
                name: "BudgetReportTransactionsBreakdownEnabled",
                schema: "auth",
                table: "UserSettings",
                type: "boolean",
                nullable: false,
                defaultValue: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "BudgetReportIncomeBreakdownEnabled",
                schema: "auth",
                table: "UserSettings");

            migrationBuilder.DropColumn(
                name: "BudgetReportTransactionsBreakdownEnabled",
                schema: "auth",
                table: "UserSettings");
        }
    }
}
