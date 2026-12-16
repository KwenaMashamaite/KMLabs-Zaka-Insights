using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KMLabs.ZakaInsights.DataAccess.Chat.Migrations
{
    /// <summary>Adds a recap checkpoint to the existing chat and its existing deletion lifecycle.</summary>
    public partial class AddChatContextCheckpoint : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ContextCheckpointJson",
                schema: "chat",
                table: "ChatSessions",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "ContextCheckpointRevision",
                schema: "chat",
                table: "ChatSessions",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ContextCheckpointJson",
                schema: "chat",
                table: "ChatSessions");

            migrationBuilder.DropColumn(
                name: "ContextCheckpointRevision",
                schema: "chat",
                table: "ChatSessions");
        }
    }
}
