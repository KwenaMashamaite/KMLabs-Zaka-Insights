using Microsoft.EntityFrameworkCore.Migrations;

namespace KMLabs.ZakaInsights.DataAccess.Settings.Migrations;

/// <summary>Adds the separate opt-in public web search preference, off for existing users.</summary>
public partial class AddFinancialChatGeneralWebSearch : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>("FinancialChatGeneralWebSearch", "UserSettings", "boolean",
            schema: "settings", nullable: false, defaultValue: false);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn("FinancialChatGeneralWebSearch", "UserSettings", schema: "settings");
    }
}
