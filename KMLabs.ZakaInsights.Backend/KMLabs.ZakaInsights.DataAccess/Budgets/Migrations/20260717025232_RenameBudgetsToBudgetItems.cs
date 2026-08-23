using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KMLabs.ZakaInsights.DataAccess.Budgets.Migrations
{
    /// <inheritdoc />
    public partial class RenameBudgetsToBudgetItems : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_BudgetComponents_Budgets_ChildBudgetId",
                schema: "budgets",
                table: "BudgetComponents");

            migrationBuilder.DropForeignKey(
                name: "FK_BudgetComponents_Budgets_ParentBudgetId",
                schema: "budgets",
                table: "BudgetComponents");

            migrationBuilder.DropForeignKey(
                name: "FK_BudgetRules_Budgets_BudgetId",
                schema: "budgets",
                table: "BudgetRules");

            migrationBuilder.DropForeignKey(
                name: "FK_Budgets_BudgetSalaries_SalaryId",
                schema: "budgets",
                table: "Budgets");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Budgets",
                schema: "budgets",
                table: "Budgets");

            migrationBuilder.RenameTable(
                name: "Budgets",
                schema: "budgets",
                newName: "BudgetItems",
                newSchema: "budgets");

            migrationBuilder.RenameColumn(
                name: "BudgetId",
                schema: "budgets",
                table: "BudgetRules",
                newName: "BudgetItemId");

            migrationBuilder.RenameIndex(
                name: "IX_BudgetRules_BudgetId",
                schema: "budgets",
                table: "BudgetRules",
                newName: "IX_BudgetRules_BudgetItemId");

            migrationBuilder.RenameColumn(
                name: "ParentBudgetId",
                schema: "budgets",
                table: "BudgetComponents",
                newName: "ParentBudgetItemId");

            migrationBuilder.RenameColumn(
                name: "ChildBudgetId",
                schema: "budgets",
                table: "BudgetComponents",
                newName: "ChildBudgetItemId");

            migrationBuilder.RenameIndex(
                name: "IX_BudgetComponents_ParentBudgetId",
                schema: "budgets",
                table: "BudgetComponents",
                newName: "IX_BudgetComponents_ParentBudgetItemId");

            migrationBuilder.RenameIndex(
                name: "IX_BudgetComponents_ChildBudgetId",
                schema: "budgets",
                table: "BudgetComponents",
                newName: "IX_BudgetComponents_ChildBudgetItemId");

            migrationBuilder.RenameColumn(
                name: "SalaryMonth",
                schema: "budgets",
                table: "BudgetItems",
                newName: "BudgetMonth");

            migrationBuilder.RenameColumn(
                name: "SalaryId",
                schema: "budgets",
                table: "BudgetItems",
                newName: "BudgetId");

            migrationBuilder.RenameIndex(
                name: "IX_Budgets_SalaryId",
                schema: "budgets",
                table: "BudgetItems",
                newName: "IX_BudgetItems_BudgetId");

            migrationBuilder.AddPrimaryKey(
                name: "PK_BudgetItems",
                schema: "budgets",
                table: "BudgetItems",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_BudgetComponents_BudgetItems_ChildBudgetItemId",
                schema: "budgets",
                table: "BudgetComponents",
                column: "ChildBudgetItemId",
                principalSchema: "budgets",
                principalTable: "BudgetItems",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_BudgetComponents_BudgetItems_ParentBudgetItemId",
                schema: "budgets",
                table: "BudgetComponents",
                column: "ParentBudgetItemId",
                principalSchema: "budgets",
                principalTable: "BudgetItems",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_BudgetItems_BudgetSalaries_BudgetId",
                schema: "budgets",
                table: "BudgetItems",
                column: "BudgetId",
                principalSchema: "budgets",
                principalTable: "BudgetSalaries",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_BudgetRules_BudgetItems_BudgetItemId",
                schema: "budgets",
                table: "BudgetRules",
                column: "BudgetItemId",
                principalSchema: "budgets",
                principalTable: "BudgetItems",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_BudgetComponents_BudgetItems_ChildBudgetItemId",
                schema: "budgets",
                table: "BudgetComponents");

            migrationBuilder.DropForeignKey(
                name: "FK_BudgetComponents_BudgetItems_ParentBudgetItemId",
                schema: "budgets",
                table: "BudgetComponents");

            migrationBuilder.DropForeignKey(
                name: "FK_BudgetItems_BudgetSalaries_BudgetId",
                schema: "budgets",
                table: "BudgetItems");

            migrationBuilder.DropForeignKey(
                name: "FK_BudgetRules_BudgetItems_BudgetItemId",
                schema: "budgets",
                table: "BudgetRules");

            migrationBuilder.DropPrimaryKey(
                name: "PK_BudgetItems",
                schema: "budgets",
                table: "BudgetItems");

            migrationBuilder.RenameTable(
                name: "BudgetItems",
                schema: "budgets",
                newName: "Budgets",
                newSchema: "budgets");

            migrationBuilder.RenameColumn(
                name: "BudgetItemId",
                schema: "budgets",
                table: "BudgetRules",
                newName: "BudgetId");

            migrationBuilder.RenameIndex(
                name: "IX_BudgetRules_BudgetItemId",
                schema: "budgets",
                table: "BudgetRules",
                newName: "IX_BudgetRules_BudgetId");

            migrationBuilder.RenameColumn(
                name: "ParentBudgetItemId",
                schema: "budgets",
                table: "BudgetComponents",
                newName: "ParentBudgetId");

            migrationBuilder.RenameColumn(
                name: "ChildBudgetItemId",
                schema: "budgets",
                table: "BudgetComponents",
                newName: "ChildBudgetId");

            migrationBuilder.RenameIndex(
                name: "IX_BudgetComponents_ParentBudgetItemId",
                schema: "budgets",
                table: "BudgetComponents",
                newName: "IX_BudgetComponents_ParentBudgetId");

            migrationBuilder.RenameIndex(
                name: "IX_BudgetComponents_ChildBudgetItemId",
                schema: "budgets",
                table: "BudgetComponents",
                newName: "IX_BudgetComponents_ChildBudgetId");

            migrationBuilder.RenameColumn(
                name: "BudgetMonth",
                schema: "budgets",
                table: "Budgets",
                newName: "SalaryMonth");

            migrationBuilder.RenameColumn(
                name: "BudgetId",
                schema: "budgets",
                table: "Budgets",
                newName: "SalaryId");

            migrationBuilder.RenameIndex(
                name: "IX_BudgetItems_BudgetId",
                schema: "budgets",
                table: "Budgets",
                newName: "IX_Budgets_SalaryId");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Budgets",
                schema: "budgets",
                table: "Budgets",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_BudgetComponents_Budgets_ChildBudgetId",
                schema: "budgets",
                table: "BudgetComponents",
                column: "ChildBudgetId",
                principalSchema: "budgets",
                principalTable: "Budgets",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_BudgetComponents_Budgets_ParentBudgetId",
                schema: "budgets",
                table: "BudgetComponents",
                column: "ParentBudgetId",
                principalSchema: "budgets",
                principalTable: "Budgets",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_BudgetRules_Budgets_BudgetId",
                schema: "budgets",
                table: "BudgetRules",
                column: "BudgetId",
                principalSchema: "budgets",
                principalTable: "Budgets",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Budgets_BudgetSalaries_SalaryId",
                schema: "budgets",
                table: "Budgets",
                column: "SalaryId",
                principalSchema: "budgets",
                principalTable: "BudgetSalaries",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
