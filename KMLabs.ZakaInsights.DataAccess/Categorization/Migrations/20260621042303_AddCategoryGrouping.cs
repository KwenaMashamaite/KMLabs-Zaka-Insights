using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace KMLabs.ZakaInsights.DataAccess.Categorization.Migrations
{
    /// <inheritdoc />
    public partial class AddCategoryGrouping : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "DescriptionContains",
                schema: "categorization",
                table: "TransactionCategoryRules",
                newName: "DescriptionValue");

            migrationBuilder.CreateTable(
                name: "TransactionCategoryComponents",
                schema: "categorization",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ParentCategoryId = table.Column<int>(type: "integer", nullable: false),
                    ChildCategoryId = table.Column<int>(type: "integer", nullable: false),
                    UserId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TransactionCategoryComponents", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TransactionCategoryComponents_TransactionCategories_ChildCa~",
                        column: x => x.ChildCategoryId,
                        principalSchema: "categorization",
                        principalTable: "TransactionCategories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TransactionCategoryComponents_TransactionCategories_ParentC~",
                        column: x => x.ParentCategoryId,
                        principalSchema: "categorization",
                        principalTable: "TransactionCategories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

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

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TransactionCategoryComponents",
                schema: "categorization");

            migrationBuilder.RenameColumn(
                name: "DescriptionValue",
                schema: "categorization",
                table: "TransactionCategoryRules",
                newName: "DescriptionContains");
        }
    }
}
