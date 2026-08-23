using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KMLabs.ZakaInsights.DataAccess.Auth.Migrations
{
    /// <inheritdoc />
    public partial class AddDocumentPasswordResetCode : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "DocumentPasswordResetCodeExpiresAt",
                schema: "auth",
                table: "UserSettings",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DocumentPasswordResetCodeHash",
                schema: "auth",
                table: "UserSettings",
                type: "character varying(128)",
                maxLength: 128,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DocumentPasswordResetCodeExpiresAt",
                schema: "auth",
                table: "UserSettings");

            migrationBuilder.DropColumn(
                name: "DocumentPasswordResetCodeHash",
                schema: "auth",
                table: "UserSettings");
        }
    }
}
