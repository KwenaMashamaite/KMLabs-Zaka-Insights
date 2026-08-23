using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KMLabs.ZakaInsights.DataAccess.Auth.Migrations
{
    /// <inheritdoc />
    public partial class AddBudgetDocumentDeliverySettings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "BudgetDocumentDeliveryDayOfMonth",
                schema: "auth",
                table: "UserSettings",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<TimeOnly>(
                name: "BudgetDocumentDeliveryTime",
                schema: "auth",
                table: "UserSettings",
                type: "time without time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "LastBudgetDocumentDeliveredPeriodEnd",
                schema: "auth",
                table: "UserSettings",
                type: "timestamp without time zone",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "BudgetDocumentDeliveryDayOfMonth",
                schema: "auth",
                table: "UserSettings");

            migrationBuilder.DropColumn(
                name: "BudgetDocumentDeliveryTime",
                schema: "auth",
                table: "UserSettings");

            migrationBuilder.DropColumn(
                name: "LastBudgetDocumentDeliveredPeriodEnd",
                schema: "auth",
                table: "UserSettings");
        }
    }
}
