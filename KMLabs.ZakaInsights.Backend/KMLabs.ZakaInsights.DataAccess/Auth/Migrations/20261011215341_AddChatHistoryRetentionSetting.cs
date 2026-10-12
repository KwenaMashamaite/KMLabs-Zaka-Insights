using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KMLabs.ZakaInsights.DataAccess.Auth.Migrations
{
    /// <inheritdoc />
    public partial class AddChatHistoryRetentionSetting : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ChatHistoryRetentionPeriod",
                schema: "auth",
                table: "UserSettings",
                type: "character varying(32)",
                maxLength: 32,
                nullable: false,
                defaultValue: "Never");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ChatHistoryRetentionPeriod",
                schema: "auth",
                table: "UserSettings");
        }
    }
}
