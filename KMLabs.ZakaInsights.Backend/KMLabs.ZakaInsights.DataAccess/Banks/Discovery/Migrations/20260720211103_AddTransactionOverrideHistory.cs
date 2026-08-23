using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Migrations
{
    /// <inheritdoc />
    public partial class AddTransactionOverrideHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "CategoryOverrideChangedAtUtc",
                schema: "discovery",
                table: "Transactions",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "DescriptionOverrideChangedAtUtc",
                schema: "discovery",
                table: "Transactions",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "TransactionOverrideHistory",
                schema: "discovery",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TransactionId = table.Column<int>(type: "integer", nullable: false),
                    Field = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    PreviousValue = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    NewValue = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    ChangedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TransactionOverrideHistory", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TransactionOverrideHistory_Transactions_TransactionId",
                        column: x => x.TransactionId,
                        principalSchema: "discovery",
                        principalTable: "Transactions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TransactionOverrideHistory_TransactionId_ChangedAtUtc",
                schema: "discovery",
                table: "TransactionOverrideHistory",
                columns: new[] { "TransactionId", "ChangedAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TransactionOverrideHistory",
                schema: "discovery");

            migrationBuilder.DropColumn(
                name: "CategoryOverrideChangedAtUtc",
                schema: "discovery",
                table: "Transactions");

            migrationBuilder.DropColumn(
                name: "DescriptionOverrideChangedAtUtc",
                schema: "discovery",
                table: "Transactions");
        }
    }
}
