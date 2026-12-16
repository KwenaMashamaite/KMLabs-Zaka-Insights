using Microsoft.EntityFrameworkCore.Migrations;

namespace KMLabs.ZakaInsights.DataAccess.Settings.Migrations;

/// <summary>Adds the explicit opt-in for eligible Financial Chat write auto approval.</summary>
public partial class AddFinancialChatWriteApproval : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>("FinancialChatAutoWriteApproval", "UserSettings", "boolean",
            schema: "settings", nullable: false, defaultValue: false);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn("FinancialChatAutoWriteApproval", "UserSettings", schema: "settings");
    }
}
