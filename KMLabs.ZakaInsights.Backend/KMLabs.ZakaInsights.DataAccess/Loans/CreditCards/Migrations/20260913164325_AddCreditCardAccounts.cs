using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace KMLabs.ZakaInsights.DataAccess.Loans.CreditCards.Migrations
{
    /// <inheritdoc />
    public partial class AddCreditCardAccounts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "loans_credit_cards");

            migrationBuilder.CreateTable(
                name: "Accounts",
                schema: "loans_credit_cards",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    UserId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Provider = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    AccountNumber = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    AccountName = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    CreditLimit = table.Column<string>(type: "text", precision: 18, scale: 2, nullable: false),
                    AmountOwed = table.Column<string>(type: "text", precision: 18, scale: 2, nullable: false),
                    AvailableCredit = table.Column<string>(type: "text", precision: 18, scale: 2, nullable: false),
                    UtilizationPercent = table.Column<string>(type: "text", precision: 7, scale: 4, nullable: false),
                    DataThrough = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Accounts", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Accounts_UserId_Provider_AccountNumber",
                schema: "loans_credit_cards",
                table: "Accounts",
                columns: new[] { "UserId", "Provider", "AccountNumber" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Accounts",
                schema: "loans_credit_cards");
        }
    }
}
