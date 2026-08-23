using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KMLabs.ZakaInsights.DataAccess.Budgets.Migrations
{
    /// <inheritdoc />
    public partial class AddBudgetSalaryMonth : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "PayDay",
                schema: "budgets",
                table: "BudgetSalaries",
                type: "integer",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PayDay",
                schema: "budgets",
                table: "BudgetSalaries");
        }
    }
}
