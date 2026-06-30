using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KMLabs.ZakaInsights.DataAccess.Categorization.Migrations
{
    /// <inheritdoc />
    public partial class AddTransactionSubcategories : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ParentCategoryId",
                schema: "categorization",
                table: "TransactionCategories",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_TransactionCategories_ParentCategoryId",
                schema: "categorization",
                table: "TransactionCategories",
                column: "ParentCategoryId");

            migrationBuilder.AddForeignKey(
                name: "FK_TransactionCategories_TransactionCategories_ParentCategoryId",
                schema: "categorization",
                table: "TransactionCategories",
                column: "ParentCategoryId",
                principalSchema: "categorization",
                principalTable: "TransactionCategories",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_TransactionCategories_TransactionCategories_ParentCategoryId",
                schema: "categorization",
                table: "TransactionCategories");

            migrationBuilder.DropIndex(
                name: "IX_TransactionCategories_ParentCategoryId",
                schema: "categorization",
                table: "TransactionCategories");

            migrationBuilder.DropColumn(
                name: "ParentCategoryId",
                schema: "categorization",
                table: "TransactionCategories");
        }
    }
}
