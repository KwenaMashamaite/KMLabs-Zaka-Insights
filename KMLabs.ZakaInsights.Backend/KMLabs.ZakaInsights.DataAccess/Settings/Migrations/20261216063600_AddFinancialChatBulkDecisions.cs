using Microsoft.EntityFrameworkCore.Migrations;

namespace KMLabs.ZakaInsights.DataAccess.Settings.Migrations;

/// <summary>Adds the opt-in manual group approval preference without changing existing accounts.</summary>
public partial class AddFinancialChatBulkDecisions : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>("FinancialChatBulkDecisions", "UserSettings", "boolean",
            schema: "settings", nullable: false, defaultValue: false);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn("FinancialChatBulkDecisions", "UserSettings", schema: "settings");
    }
}
