using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace KMLabs.ZakaInsights.DataAccess.Budgets.Migrations
{
    /// <inheritdoc />
    public partial class AddBudgetAllocationBySalary : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "SalaryId",
                schema: "budgets",
                table: "Budgets",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "SalaryMonth",
                schema: "budgets",
                table: "Budgets",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "BudgetSalaries",
                schema: "budgets",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    UserId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    FromMonth = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ToMonth = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BudgetSalaries", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Budgets_SalaryId",
                schema: "budgets",
                table: "Budgets",
                column: "SalaryId");

            migrationBuilder.CreateIndex(
                name: "IX_BudgetSalaries_UserId_FromMonth_ToMonth",
                schema: "budgets",
                table: "BudgetSalaries",
                columns: new[] { "UserId", "FromMonth", "ToMonth" });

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

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Budgets_BudgetSalaries_SalaryId",
                schema: "budgets",
                table: "Budgets");

            migrationBuilder.DropTable(
                name: "BudgetSalaries",
                schema: "budgets");

            migrationBuilder.DropIndex(
                name: "IX_Budgets_SalaryId",
                schema: "budgets",
                table: "Budgets");

            migrationBuilder.DropColumn(
                name: "SalaryId",
                schema: "budgets",
                table: "Budgets");

            migrationBuilder.DropColumn(
                name: "SalaryMonth",
                schema: "budgets",
                table: "Budgets");
        }
    }
}
