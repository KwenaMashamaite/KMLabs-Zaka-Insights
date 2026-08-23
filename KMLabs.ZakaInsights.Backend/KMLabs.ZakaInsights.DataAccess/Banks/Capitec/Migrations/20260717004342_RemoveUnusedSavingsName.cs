using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KMLabs.ZakaInsights.DataAccess.Banks.Capitec.Migrations
{
    /// <inheritdoc />
    public partial class RemoveUnusedSavingsName : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SavingsName",
                schema: "capitec",
                table: "Accounts");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "SavingsName",
                schema: "capitec",
                table: "Accounts",
                type: "character varying(120)",
                maxLength: 120,
                nullable: true);
        }
    }
}
