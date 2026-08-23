using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Migrations
{
    /// <inheritdoc />
    public partial class EnforceTransactionOverrideHistoryField : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddCheckConstraint(
                name: "CK_TransactionOverrideHistory_Field",
                schema: "discovery",
                table: "TransactionOverrideHistory",
                sql: "\"Field\" IN ('Description', 'Category')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_TransactionOverrideHistory_Field",
                schema: "discovery",
                table: "TransactionOverrideHistory");
        }
    }
}
