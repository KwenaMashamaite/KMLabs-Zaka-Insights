using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KMLabs.ZakaInsights.DataAccess.Settings.Migrations
{
    /// <summary>Adds an optional opening preference without changing the existing default.</summary>
    public partial class AddFinancialChatOpeningPreference : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "OpenLastFinancialChat",
                schema: "settings",
                table: "UserSettings",
                type: "boolean",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "OpenLastFinancialChat",
                schema: "settings",
                table: "UserSettings");
        }
    }
}
