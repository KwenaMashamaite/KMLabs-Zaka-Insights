using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KMLabs.ZakaInsights.DataAccess.Budgets.Migrations
{
    /// <inheritdoc />
    public partial class AddBudgetItemMinimumAmountTarget : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsMinimumAmount",
                schema: "budgets",
                table: "BudgetItems",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsMinimumAmount",
                schema: "budgets",
                table: "BudgetItems");
        }
    }
}
