using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KMLabs.ZakaInsights.DataAccess.Categorization.Migrations
{
    /// <inheritdoc />
    public partial class AddRulesBasedOnCatAndDesc : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MatchType",
                schema: "categorization",
                table: "TransactionCategoryRules");

            migrationBuilder.DropColumn(
                name: "MatchValue",
                schema: "categorization",
                table: "TransactionCategoryRules");

            migrationBuilder.AddColumn<string>(
                name: "Category",
                schema: "categorization",
                table: "TransactionCategoryRules",
                type: "character varying(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DescriptionContains",
                schema: "categorization",
                table: "TransactionCategoryRules",
                type: "character varying(240)",
                maxLength: 240,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Category",
                schema: "categorization",
                table: "TransactionCategoryRules");

            migrationBuilder.DropColumn(
                name: "DescriptionContains",
                schema: "categorization",
                table: "TransactionCategoryRules");

            migrationBuilder.AddColumn<string>(
                name: "MatchType",
                schema: "categorization",
                table: "TransactionCategoryRules",
                type: "character varying(40)",
                maxLength: 40,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "MatchValue",
                schema: "categorization",
                table: "TransactionCategoryRules",
                type: "character varying(240)",
                maxLength: 240,
                nullable: false,
                defaultValue: "");
        }
    }
}
