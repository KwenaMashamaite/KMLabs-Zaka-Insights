using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Migrations
{
    /// <inheritdoc />
    public partial class AddUtilisationPerc : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "UtilizationTargetPercent",
                schema: "discovery",
                table: "Accounts",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "UtilizationTargetPercent",
                schema: "discovery",
                table: "Accounts");
        }
    }
}
