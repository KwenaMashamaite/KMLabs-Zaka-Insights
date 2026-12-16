using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KMLabs.ZakaInsights.DataAccess.Settings.Migrations;

public partial class AddFinancialChatFollowUpPreference : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>(
            name: "FinancialChatInterruptOnFollowUp",
            schema: "settings",
            table: "UserSettings",
            type: "boolean",
            nullable: false,
            defaultValue: false);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "FinancialChatInterruptOnFollowUp",
            schema: "settings",
            table: "UserSettings");
    }
}
