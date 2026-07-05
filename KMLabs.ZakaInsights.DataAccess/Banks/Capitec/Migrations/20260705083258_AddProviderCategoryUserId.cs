using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KMLabs.ZakaInsights.DataAccess.Banks.Capitec.Migrations
{
    /// <inheritdoc />
    public partial class AddProviderCategoryUserId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Classifications_Name",
                schema: "capitec",
                table: "Classifications");

            migrationBuilder.AddColumn<string>(
                name: "UserId",
                schema: "capitec",
                table: "Classifications",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Classifications_UserId_Name",
                schema: "capitec",
                table: "Classifications",
                columns: new[] { "UserId", "Name" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Classifications_UserId_Name",
                schema: "capitec",
                table: "Classifications");

            migrationBuilder.DropColumn(
                name: "UserId",
                schema: "capitec",
                table: "Classifications");

            migrationBuilder.CreateIndex(
                name: "IX_Classifications_Name",
                schema: "capitec",
                table: "Classifications",
                column: "Name",
                unique: true);
        }
    }
}
