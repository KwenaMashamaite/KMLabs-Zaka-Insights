using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KMLabs.ZakaInsights.DataAccess.Auth.Migrations
{
    /// <inheritdoc />
    public partial class AddMobileRefreshSessions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "RefreshSessionId",
                schema: "auth",
                table: "AccessTokens",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "RefreshSessions",
                schema: "auth",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    TokenHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ExpiresAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RefreshSessions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RefreshSessions_Users_UserId",
                        column: x => x.UserId,
                        principalSchema: "auth",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "UsedRefreshTokens",
                schema: "auth",
                columns: table => new
                {
                    TokenHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    SessionId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UsedRefreshTokens", x => x.TokenHash);
                    table.ForeignKey(
                        name: "FK_UsedRefreshTokens_RefreshSessions_SessionId",
                        column: x => x.SessionId,
                        principalSchema: "auth",
                        principalTable: "RefreshSessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AccessTokens_RefreshSessionId",
                schema: "auth",
                table: "AccessTokens",
                column: "RefreshSessionId");

            migrationBuilder.CreateIndex(
                name: "IX_RefreshSessions_ExpiresAt",
                schema: "auth",
                table: "RefreshSessions",
                column: "ExpiresAt");

            migrationBuilder.CreateIndex(
                name: "IX_RefreshSessions_TokenHash",
                schema: "auth",
                table: "RefreshSessions",
                column: "TokenHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RefreshSessions_UserId",
                schema: "auth",
                table: "RefreshSessions",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_UsedRefreshTokens_SessionId",
                schema: "auth",
                table: "UsedRefreshTokens",
                column: "SessionId");

            migrationBuilder.AddForeignKey(
                name: "FK_AccessTokens_RefreshSessions_RefreshSessionId",
                schema: "auth",
                table: "AccessTokens",
                column: "RefreshSessionId",
                principalSchema: "auth",
                principalTable: "RefreshSessions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AccessTokens_RefreshSessions_RefreshSessionId",
                schema: "auth",
                table: "AccessTokens");

            migrationBuilder.DropTable(
                name: "UsedRefreshTokens",
                schema: "auth");

            migrationBuilder.DropTable(
                name: "RefreshSessions",
                schema: "auth");

            migrationBuilder.DropIndex(
                name: "IX_AccessTokens_RefreshSessionId",
                schema: "auth",
                table: "AccessTokens");

            migrationBuilder.DropColumn(
                name: "RefreshSessionId",
                schema: "auth",
                table: "AccessTokens");
        }
    }
}
