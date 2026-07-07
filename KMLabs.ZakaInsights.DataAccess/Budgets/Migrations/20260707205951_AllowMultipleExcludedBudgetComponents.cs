using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KMLabs.ZakaInsights.DataAccess.Budgets.Migrations
{
    /// <inheritdoc />
    public partial class AllowMultipleExcludedBudgetComponents : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_BudgetComponents_ChildBudgetId",
                schema: "budgets",
                table: "BudgetComponents");

            migrationBuilder.CreateIndex(
                name: "IX_BudgetComponents_ChildBudgetId",
                schema: "budgets",
                table: "BudgetComponents",
                column: "ChildBudgetId",
                unique: true,
                filter: "\"IsExcluded\" = FALSE");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_BudgetComponents_ChildBudgetId",
                schema: "budgets",
                table: "BudgetComponents");

            migrationBuilder.CreateIndex(
                name: "IX_BudgetComponents_ChildBudgetId",
                schema: "budgets",
                table: "BudgetComponents",
                column: "ChildBudgetId",
                unique: true);
        }
    }
}
