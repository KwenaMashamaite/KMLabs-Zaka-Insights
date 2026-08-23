using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KMLabs.ZakaInsights.DataAccess.Categorization.Migrations
{
    /// <inheritdoc />
    public partial class UpdateTransactionCategoryIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_TransactionCategoryComponents_ChildCategoryId",
                schema: "categorization",
                table: "TransactionCategoryComponents");

            migrationBuilder.DropIndex(
                name: "IX_TransactionCategoryComponents_ParentCategoryId",
                schema: "categorization",
                table: "TransactionCategoryComponents");

            migrationBuilder.CreateIndex(
                name: "IX_TransactionCategoryComponents_ChildCategoryId",
                schema: "categorization",
                table: "TransactionCategoryComponents",
                column: "ChildCategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_TransactionCategoryComponents_ParentCategoryId_ChildCategor~",
                schema: "categorization",
                table: "TransactionCategoryComponents",
                columns: new[] { "ParentCategoryId", "ChildCategoryId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_TransactionCategoryComponents_ChildCategoryId",
                schema: "categorization",
                table: "TransactionCategoryComponents");

            migrationBuilder.DropIndex(
                name: "IX_TransactionCategoryComponents_ParentCategoryId_ChildCategor~",
                schema: "categorization",
                table: "TransactionCategoryComponents");

            migrationBuilder.CreateIndex(
                name: "IX_TransactionCategoryComponents_ChildCategoryId",
                schema: "categorization",
                table: "TransactionCategoryComponents",
                column: "ChildCategoryId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TransactionCategoryComponents_ParentCategoryId",
                schema: "categorization",
                table: "TransactionCategoryComponents",
                column: "ParentCategoryId");
        }
    }
}
