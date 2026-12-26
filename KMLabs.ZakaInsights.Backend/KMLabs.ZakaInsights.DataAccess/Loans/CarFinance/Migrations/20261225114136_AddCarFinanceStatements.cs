using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace KMLabs.ZakaInsights.DataAccess.Loans.CarFinance.Migrations
{
    /// <inheritdoc />
    public partial class AddCarFinanceStatements : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "loans_car_finance");

            migrationBuilder.CreateTable(
                name: "Accounts",
                schema: "loans_car_finance",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    UserId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Provider = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    AccountNumber = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Accounts", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Statements",
                schema: "loans_car_finance",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    AccountId = table.Column<int>(type: "integer", nullable: false),
                    DocumentId = table.Column<int>(type: "integer", nullable: true),
                    InvoiceNumber = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    VehicleDescription = table.Column<string>(type: "text", nullable: false),
                    RegistrationNumber = table.Column<string>(type: "text", nullable: true),
                    StatementDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    PeriodStart = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    PeriodEnd = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CommencedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ExpiryDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    OriginalTermMonths = table.Column<int>(type: "integer", nullable: false),
                    RemainingInstalments = table.Column<int>(type: "integer", nullable: false),
                    OriginalCapital = table.Column<string>(type: "text", precision: 18, scale: 2, nullable: false),
                    OutstandingCapital = table.Column<string>(type: "text", precision: 18, scale: 2, nullable: false),
                    ActualContractBalance = table.Column<string>(type: "text", precision: 18, scale: 2, nullable: false),
                    InstalmentAmount = table.Column<string>(type: "text", precision: 18, scale: 2, nullable: false),
                    Frequency = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    BalloonResidual = table.Column<string>(type: "text", precision: 18, scale: 2, nullable: false),
                    AdvanceAmount = table.Column<string>(type: "text", precision: 18, scale: 2, nullable: false),
                    ArrearAmount = table.Column<string>(type: "text", precision: 18, scale: 2, nullable: false),
                    InstalmentDueDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    InstalmentDueAmount = table.Column<string>(type: "text", precision: 18, scale: 2, nullable: false),
                    AmountDue = table.Column<string>(type: "text", precision: 18, scale: 2, nullable: false),
                    PaymentsReceived = table.Column<string>(type: "text", precision: 18, scale: 2, nullable: false),
                    Interest = table.Column<string>(type: "text", precision: 18, scale: 2, nullable: false),
                    Fees = table.Column<string>(type: "text", precision: 18, scale: 2, nullable: false),
                    OpeningBalance = table.Column<string>(type: "text", precision: 18, scale: 2, nullable: false),
                    UploadedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Statements", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Statements_Accounts_AccountId",
                        column: x => x.AccountId,
                        principalSchema: "loans_car_finance",
                        principalTable: "Accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Transactions",
                schema: "loans_car_finance",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    StatementId = table.Column<int>(type: "integer", nullable: false),
                    Sequence = table.Column<int>(type: "integer", nullable: false),
                    Date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Description = table.Column<string>(type: "text", nullable: false),
                    Amount = table.Column<string>(type: "text", precision: 18, scale: 2, nullable: false),
                    IsCredit = table.Column<bool>(type: "boolean", nullable: false),
                    Balance = table.Column<string>(type: "text", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Transactions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Transactions_Statements_StatementId",
                        column: x => x.StatementId,
                        principalSchema: "loans_car_finance",
                        principalTable: "Statements",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Accounts_UserId_Provider_AccountNumber",
                schema: "loans_car_finance",
                table: "Accounts",
                columns: new[] { "UserId", "Provider", "AccountNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Statements_AccountId_InvoiceNumber",
                schema: "loans_car_finance",
                table: "Statements",
                columns: new[] { "AccountId", "InvoiceNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Statements_AccountId_PeriodStart_PeriodEnd",
                schema: "loans_car_finance",
                table: "Statements",
                columns: new[] { "AccountId", "PeriodStart", "PeriodEnd" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Statements_DocumentId",
                schema: "loans_car_finance",
                table: "Statements",
                column: "DocumentId");

            migrationBuilder.CreateIndex(
                name: "IX_Transactions_StatementId_Sequence",
                schema: "loans_car_finance",
                table: "Transactions",
                columns: new[] { "StatementId", "Sequence" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Transactions",
                schema: "loans_car_finance");

            migrationBuilder.DropTable(
                name: "Statements",
                schema: "loans_car_finance");

            migrationBuilder.DropTable(
                name: "Accounts",
                schema: "loans_car_finance");
        }
    }
}
