using Microsoft.EntityFrameworkCore.Migrations;

namespace KMLabs.ZakaInsights.DataAccess.Settings.Migrations;

/// <summary>Adds an optional non-secret override for interactive Financial Chat without changing host defaults.</summary>
public partial class AddFinancialChatProviderSettings : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "FinancialChatProviderSettings",
            schema: "settings",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false),
                Provider = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                Model = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                Reasoning = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true)
            },
            constraints: table => table.PrimaryKey("PK_FinancialChatProviderSettings", item => item.Id));
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "FinancialChatProviderSettings", schema: "settings");
    }
}
