using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Migrations
{
    /// <inheritdoc />
    public partial class AddTransactionSplitting : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ParentTransactionId",
                schema: "discovery",
                table: "Transactions",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Transactions_ParentTransactionId",
                schema: "discovery",
                table: "Transactions",
                column: "ParentTransactionId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Transactions_ParentTransactionId_NotSelf",
                schema: "discovery",
                table: "Transactions",
                sql: "\"ParentTransactionId\" IS NULL OR \"ParentTransactionId\" <> \"Id\"");

            migrationBuilder.AddForeignKey(
                name: "FK_Transactions_Transactions_ParentTransactionId",
                schema: "discovery",
                table: "Transactions",
                column: "ParentTransactionId",
                principalSchema: "discovery",
                principalTable: "Transactions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Transactions_Transactions_ParentTransactionId",
                schema: "discovery",
                table: "Transactions");

            migrationBuilder.DropIndex(
                name: "IX_Transactions_ParentTransactionId",
                schema: "discovery",
                table: "Transactions");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Transactions_ParentTransactionId_NotSelf",
                schema: "discovery",
                table: "Transactions");

            migrationBuilder.DropColumn(
                name: "ParentTransactionId",
                schema: "discovery",
                table: "Transactions");
        }
    }
}
