using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Migrations
{
    /// <inheritdoc />
    public partial class AddTransactionNames : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "NameOverride",
                schema: "discovery",
                table: "Transactions",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "TransactionNameRules",
                schema: "discovery",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    UserId = table.Column<string>(type: "text", nullable: false),
                    TransactionId = table.Column<int>(type: "integer", nullable: true),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    ApplyToFutureTransactions = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TransactionNameRules", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TransactionNameRules_UserId_Description",
                schema: "discovery",
                table: "TransactionNameRules",
                columns: new[] { "UserId", "Description" });

            migrationBuilder.CreateIndex(
                name: "IX_TransactionNameRules_UserId_TransactionId",
                schema: "discovery",
                table: "TransactionNameRules",
                columns: new[] { "UserId", "TransactionId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TransactionNameRules",
                schema: "discovery");

            migrationBuilder.DropColumn(
                name: "NameOverride",
                schema: "discovery",
                table: "Transactions");
        }
    }
}
