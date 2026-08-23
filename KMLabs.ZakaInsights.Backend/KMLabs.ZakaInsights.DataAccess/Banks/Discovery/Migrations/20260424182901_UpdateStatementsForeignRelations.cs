using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Migrations
{
    /// <inheritdoc />
    public partial class UpdateStatementsForeignRelations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CreditCardStatements_Accounts_DiscoveryAccountId",
                schema: "discovery",
                table: "CreditCardStatements");

            migrationBuilder.DropForeignKey(
                name: "FK_TransactionAccountStatements_Accounts_DiscoveryAccountId",
                schema: "discovery",
                table: "TransactionAccountStatements");

            migrationBuilder.DropIndex(
                name: "IX_TransactionAccountStatements_DiscoveryAccountId",
                schema: "discovery",
                table: "TransactionAccountStatements");

            migrationBuilder.DropIndex(
                name: "IX_CreditCardStatements_DiscoveryAccountId",
                schema: "discovery",
                table: "CreditCardStatements");

            migrationBuilder.DropColumn(
                name: "DiscoveryAccountId",
                schema: "discovery",
                table: "TransactionAccountStatements");

            migrationBuilder.DropColumn(
                name: "DiscoveryAccountId",
                schema: "discovery",
                table: "CreditCardStatements");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "DiscoveryAccountId",
                schema: "discovery",
                table: "TransactionAccountStatements",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DiscoveryAccountId",
                schema: "discovery",
                table: "CreditCardStatements",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_TransactionAccountStatements_DiscoveryAccountId",
                schema: "discovery",
                table: "TransactionAccountStatements",
                column: "DiscoveryAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_CreditCardStatements_DiscoveryAccountId",
                schema: "discovery",
                table: "CreditCardStatements",
                column: "DiscoveryAccountId");

            migrationBuilder.AddForeignKey(
                name: "FK_CreditCardStatements_Accounts_DiscoveryAccountId",
                schema: "discovery",
                table: "CreditCardStatements",
                column: "DiscoveryAccountId",
                principalSchema: "discovery",
                principalTable: "Accounts",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_TransactionAccountStatements_Accounts_DiscoveryAccountId",
                schema: "discovery",
                table: "TransactionAccountStatements",
                column: "DiscoveryAccountId",
                principalSchema: "discovery",
                principalTable: "Accounts",
                principalColumn: "Id");
        }
    }
}
