using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KMLabs.ZakaInsights.DataAccess.Settings.Migrations
{
    /// <summary>Adds the default-review preference without changing any saved chat.</summary>
    public partial class AddChatDictationAutoSend : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "ChatDictationAutoSend",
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
                name: "ChatDictationAutoSend",
                schema: "settings",
                table: "UserSettings");
        }
    }
}
