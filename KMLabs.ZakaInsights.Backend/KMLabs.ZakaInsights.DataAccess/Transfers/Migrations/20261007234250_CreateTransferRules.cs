using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace KMLabs.ZakaInsights.DataAccess.Transfers.Migrations
{
    /// <inheritdoc />
    public partial class CreateTransferRules : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "transfers");

            migrationBuilder.CreateTable(
                name: "TransferRules",
                schema: "transfers",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    UserId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Type = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    SourceProvider = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    SourceAccountNumber = table.Column<string>(type: "text", nullable: false),
                    SourceDescription = table.Column<string>(type: "text", nullable: false),
                    SourceCategory = table.Column<string>(type: "text", nullable: false),
                    DestinationProvider = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    DestinationAccountNumber = table.Column<string>(type: "text", nullable: false),
                    DestinationDescription = table.Column<string>(type: "text", nullable: false),
                    DestinationCategory = table.Column<string>(type: "text", nullable: false),
                    ApplyToExistingTransactions = table.Column<bool>(type: "boolean", nullable: false),
                    ApplyToFutureTransactions = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TransferRules", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TransferRules_UserId",
                schema: "transfers",
                table: "TransferRules",
                column: "UserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TransferRules",
                schema: "transfers");
        }
    }
}
