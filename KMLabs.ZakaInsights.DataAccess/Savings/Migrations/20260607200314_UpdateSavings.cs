using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KMLabs.ZakaInsights.DataAccess.Savings.Migrations
{
    /// <inheritdoc />
    public partial class UpdateSavings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SavedAmount",
                schema: "savings",
                table: "Targets");

            migrationBuilder.AddColumn<string>(
                name: "AccountNumber",
                schema: "savings",
                table: "Targets",
                type: "character varying(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_Targets_UserId_AccountNumber",
                schema: "savings",
                table: "Targets",
                columns: new[] { "UserId", "AccountNumber" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Targets_UserId_AccountNumber",
                schema: "savings",
                table: "Targets");

            migrationBuilder.DropColumn(
                name: "AccountNumber",
                schema: "savings",
                table: "Targets");

            migrationBuilder.AddColumn<decimal>(
                name: "SavedAmount",
                schema: "savings",
                table: "Targets",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);
        }
    }
}
