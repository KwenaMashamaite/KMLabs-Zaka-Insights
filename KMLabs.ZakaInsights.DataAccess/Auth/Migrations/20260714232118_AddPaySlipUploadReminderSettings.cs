using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KMLabs.ZakaInsights.DataAccess.Auth.Migrations
{
    /// <inheritdoc />
    public partial class AddPaySlipUploadReminderSettings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "LastPaySlipUploadReminderSentAt",
                schema: "auth",
                table: "UserSettings",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "PaySlipUploadReminderBudgetMonth",
                schema: "auth",
                table: "UserSettings",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PaySlipUploadReminderDayOfMonth",
                schema: "auth",
                table: "UserSettings",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PaySlipUploadReminderFrequencyDays",
                schema: "auth",
                table: "UserSettings",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PaySlipUploadReminderMaxTimes",
                schema: "auth",
                table: "UserSettings",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PaySlipUploadReminderSentCount",
                schema: "auth",
                table: "UserSettings",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<TimeOnly>(
                name: "PaySlipUploadReminderTime",
                schema: "auth",
                table: "UserSettings",
                type: "time without time zone",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "PaySlipUploadRemindersEnabled",
                schema: "auth",
                table: "UserSettings",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LastPaySlipUploadReminderSentAt",
                schema: "auth",
                table: "UserSettings");

            migrationBuilder.DropColumn(
                name: "PaySlipUploadReminderBudgetMonth",
                schema: "auth",
                table: "UserSettings");

            migrationBuilder.DropColumn(
                name: "PaySlipUploadReminderDayOfMonth",
                schema: "auth",
                table: "UserSettings");

            migrationBuilder.DropColumn(
                name: "PaySlipUploadReminderFrequencyDays",
                schema: "auth",
                table: "UserSettings");

            migrationBuilder.DropColumn(
                name: "PaySlipUploadReminderMaxTimes",
                schema: "auth",
                table: "UserSettings");

            migrationBuilder.DropColumn(
                name: "PaySlipUploadReminderSentCount",
                schema: "auth",
                table: "UserSettings");

            migrationBuilder.DropColumn(
                name: "PaySlipUploadReminderTime",
                schema: "auth",
                table: "UserSettings");

            migrationBuilder.DropColumn(
                name: "PaySlipUploadRemindersEnabled",
                schema: "auth",
                table: "UserSettings");
        }
    }
}
