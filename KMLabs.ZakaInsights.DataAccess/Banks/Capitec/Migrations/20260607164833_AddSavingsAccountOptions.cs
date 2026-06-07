using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KMLabs.ZakaInsights.DataAccess.Banks.Capitec.Migrations
{
    /// <inheritdoc />
    public partial class AddSavingsAccountOptions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsSavingsAccount",
                schema: "capitec",
                table: "Accounts",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "Name",
                schema: "capitec",
                table: "Accounts",
                type: "character varying(120)",
                maxLength: 120,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "SavingsName",
                schema: "capitec",
                table: "Accounts",
                type: "character varying(120)",
                maxLength: 120,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsSavingsAccount",
                schema: "capitec",
                table: "Accounts");

            migrationBuilder.DropColumn(
                name: "Name",
                schema: "capitec",
                table: "Accounts");

            migrationBuilder.DropColumn(
                name: "SavingsName",
                schema: "capitec",
                table: "Accounts");
        }
    }
}
