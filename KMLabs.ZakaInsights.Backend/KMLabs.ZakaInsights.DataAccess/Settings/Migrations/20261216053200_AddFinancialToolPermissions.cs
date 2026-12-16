using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KMLabs.ZakaInsights.DataAccess.Settings.Migrations;

/// <summary>Adds nullable account settings for Financial Chat tool restrictions.</summary>
public partial class AddFinancialToolPermissions : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "FinancialToolPermissionPreferences",
            schema: "settings",
            table: "UserSettings",
            type: "character varying(12000)",
            maxLength: 12000,
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "FinancialToolPermissionPreferences", schema: "settings", table: "UserSettings");
    }
}
