using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KMLabs.ZakaInsights.DataAccess.Budgets.Migrations
{
    /// <inheritdoc />
    public partial class AddBudgetByCategory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "TransactionCategoryId",
                schema: "budgets",
                table: "Budgets",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TransactionCategoryName",
                schema: "budgets",
                table: "Budgets",
                type: "character varying(120)",
                maxLength: 120,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "TransactionCategoryId",
                schema: "budgets",
                table: "Budgets");

            migrationBuilder.DropColumn(
                name: "TransactionCategoryName",
                schema: "budgets",
                table: "Budgets");
        }
    }
}
