using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KMLabs.ZakaInsights.DataAccess.Auth.Migrations
{
    /// <inheritdoc />
    public partial class AddNotificationPreferences : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "BudgetFinalizationUpdatesEnabled",
                schema: "auth",
                table: "UserSettings",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<bool>(
                name: "BudgetPeriodUpdatesEnabled",
                schema: "auth",
                table: "UserSettings",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<bool>(
                name: "GeneratedReportEmailsEnabled",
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
                name: "BudgetFinalizationUpdatesEnabled",
                schema: "auth",
                table: "UserSettings");

            migrationBuilder.DropColumn(
                name: "BudgetPeriodUpdatesEnabled",
                schema: "auth",
                table: "UserSettings");

            migrationBuilder.DropColumn(
                name: "GeneratedReportEmailsEnabled",
                schema: "auth",
                table: "UserSettings");
        }
    }
}
