using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KMLabs.ZakaInsights.DataAccess.Banks.Capitec.Migrations
{
    /// <inheritdoc />
    public partial class AddTransactionSplitting : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ParentTransactionId",
                schema: "capitec",
                table: "Transactions",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Transactions_ParentTransactionId",
                schema: "capitec",
                table: "Transactions",
                column: "ParentTransactionId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Transactions_ParentTransactionId_NotSelf",
                schema: "capitec",
                table: "Transactions",
                sql: "\"ParentTransactionId\" IS NULL OR \"ParentTransactionId\" <> \"Id\"");

            migrationBuilder.AddForeignKey(
                name: "FK_Transactions_Transactions_ParentTransactionId",
                schema: "capitec",
                table: "Transactions",
                column: "ParentTransactionId",
                principalSchema: "capitec",
                principalTable: "Transactions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Transactions_Transactions_ParentTransactionId",
                schema: "capitec",
                table: "Transactions");

            migrationBuilder.DropIndex(
                name: "IX_Transactions_ParentTransactionId",
                schema: "capitec",
                table: "Transactions");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Transactions_ParentTransactionId_NotSelf",
                schema: "capitec",
                table: "Transactions");

            migrationBuilder.DropColumn(
                name: "ParentTransactionId",
                schema: "capitec",
                table: "Transactions");
        }
    }
}
