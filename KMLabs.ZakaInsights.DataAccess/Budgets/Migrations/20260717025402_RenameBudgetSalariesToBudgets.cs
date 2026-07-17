using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KMLabs.ZakaInsights.DataAccess.Budgets.Migrations
{
    /// <inheritdoc />
    public partial class RenameBudgetSalariesToBudgets : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_BudgetItems_BudgetSalaries_BudgetId",
                schema: "budgets",
                table: "BudgetItems");

            migrationBuilder.DropPrimaryKey(
                name: "PK_BudgetSalaries",
                schema: "budgets",
                table: "BudgetSalaries");

            migrationBuilder.RenameTable(
                name: "BudgetSalaries",
                schema: "budgets",
                newName: "Budgets",
                newSchema: "budgets");

            migrationBuilder.RenameIndex(
                name: "IX_BudgetSalaries_UserId_FromMonth_ToMonth",
                schema: "budgets",
                table: "Budgets",
                newName: "IX_Budgets_UserId_FromMonth_ToMonth");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Budgets",
                schema: "budgets",
                table: "Budgets",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_BudgetItems_Budgets_BudgetId",
                schema: "budgets",
                table: "BudgetItems",
                column: "BudgetId",
                principalSchema: "budgets",
                principalTable: "Budgets",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_BudgetItems_Budgets_BudgetId",
                schema: "budgets",
                table: "BudgetItems");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Budgets",
                schema: "budgets",
                table: "Budgets");

            migrationBuilder.RenameTable(
                name: "Budgets",
                schema: "budgets",
                newName: "BudgetSalaries",
                newSchema: "budgets");

            migrationBuilder.RenameIndex(
                name: "IX_Budgets_UserId_FromMonth_ToMonth",
                schema: "budgets",
                table: "BudgetSalaries",
                newName: "IX_BudgetSalaries_UserId_FromMonth_ToMonth");

            migrationBuilder.AddPrimaryKey(
                name: "PK_BudgetSalaries",
                schema: "budgets",
                table: "BudgetSalaries",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_BudgetItems_BudgetSalaries_BudgetId",
                schema: "budgets",
                table: "BudgetItems",
                column: "BudgetId",
                principalSchema: "budgets",
                principalTable: "BudgetSalaries",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
