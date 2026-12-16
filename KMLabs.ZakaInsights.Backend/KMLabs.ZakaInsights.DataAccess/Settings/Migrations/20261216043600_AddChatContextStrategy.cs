using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KMLabs.ZakaInsights.DataAccess.Settings.Migrations
{
    /// <summary>Adds an optional account preference without modifying existing chats.</summary>
    public partial class AddChatContextStrategy : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ChatContextStrategyKey",
                schema: "settings",
                table: "UserSettings",
                type: "character varying(32)",
                maxLength: 32,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ChatContextStrategyKey",
                schema: "settings",
                table: "UserSettings");
        }
    }
}
