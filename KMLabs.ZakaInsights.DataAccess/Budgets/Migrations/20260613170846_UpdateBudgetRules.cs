using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace KMLabs.ZakaInsights.DataAccess.Budgets.Migrations
{
    /// <inheritdoc />
    public partial class UpdateBudgetRules : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsCommitted",
                schema: "budgets",
                table: "BudgetSalaries",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsSystemGenerated",
                schema: "budgets",
                table: "Budgets",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "BudgetComponents",
                schema: "budgets",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ParentBudgetId = table.Column<int>(type: "integer", nullable: false),
                    ChildBudgetId = table.Column<int>(type: "integer", nullable: false),
                    UserId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BudgetComponents", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BudgetComponents_Budgets_ChildBudgetId",
                        column: x => x.ChildBudgetId,
                        principalSchema: "budgets",
                        principalTable: "Budgets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BudgetComponents_Budgets_ParentBudgetId",
                        column: x => x.ParentBudgetId,
                        principalSchema: "budgets",
                        principalTable: "Budgets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_BudgetComponents_ChildBudgetId",
                schema: "budgets",
                table: "BudgetComponents",
                column: "ChildBudgetId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BudgetComponents_ParentBudgetId",
                schema: "budgets",
                table: "BudgetComponents",
                column: "ParentBudgetId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BudgetComponents",
                schema: "budgets");

            migrationBuilder.DropColumn(
                name: "IsCommitted",
                schema: "budgets",
                table: "BudgetSalaries");

            migrationBuilder.DropColumn(
                name: "IsSystemGenerated",
                schema: "budgets",
                table: "Budgets");
        }
    }
}
