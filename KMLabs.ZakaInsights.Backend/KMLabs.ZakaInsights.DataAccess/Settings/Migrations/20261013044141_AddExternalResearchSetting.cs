using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KMLabs.ZakaInsights.DataAccess.Settings.Migrations
{
    /// <inheritdoc />
    public partial class AddExternalResearchSetting : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "ExternalResearchEnabled",
                schema: "settings",
                table: "UserSettings",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ExternalResearchEnabled",
                schema: "settings",
                table: "UserSettings");
        }
    }
}
