using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KMLabs.ZakaInsights.DataAccess.Documents.Migrations
{
    /// <inheritdoc />
    public partial class AddGeneratedDocumentStorageKey : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "StorageKey",
                schema: "documents",
                table: "Documents",
                type: "character varying(512)",
                maxLength: 512,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Documents_UserId_StorageKey",
                schema: "documents",
                table: "Documents",
                columns: new[] { "UserId", "StorageKey" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Documents_UserId_StorageKey",
                schema: "documents",
                table: "Documents");

            migrationBuilder.DropColumn(
                name: "StorageKey",
                schema: "documents",
                table: "Documents");
        }
    }
}
