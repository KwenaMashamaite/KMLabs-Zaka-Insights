using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace KMLabs.ZakaInsights.DataAccess.Benefits.PetrolCard.StandardBank.Migrations
{
    /// <inheritdoc />
    public partial class InitialStandardBankPetrolCard : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "benefits");

            migrationBuilder.CreateTable(
                name: "PetrolCards",
                schema: "benefits",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    UserId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    CompanyLimit = table.Column<string>(type: "text", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PetrolCards", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Statements",
                schema: "benefits",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    PetrolCardId = table.Column<int>(type: "integer", nullable: false),
                    StatementMonth = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CompanyName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    TotalAmount = table.Column<string>(type: "text", nullable: false),
                    DocumentId = table.Column<int>(type: "integer", nullable: true),
                    UploadedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Statements", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Statements_PetrolCards_PetrolCardId",
                        column: x => x.PetrolCardId,
                        principalSchema: "benefits",
                        principalTable: "PetrolCards",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Transactions",
                schema: "benefits",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    StatementId = table.Column<int>(type: "integer", nullable: false),
                    TransactionDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    TransactionTime = table.Column<TimeSpan>(type: "interval", nullable: true),
                    Description = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Merchant = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    Town = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    OilCompany = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    Odometer = table.Column<int>(type: "integer", nullable: true),
                    DistanceKilometres = table.Column<int>(type: "integer", nullable: true),
                    Litres = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: true),
                    TotalAmount = table.Column<string>(type: "text", nullable: false),
                    VatInclusiveAmount = table.Column<string>(type: "text", nullable: true),
                    InterestAmount = table.Column<string>(type: "text", nullable: true),
                    CostPerLitre = table.Column<string>(type: "text", nullable: true),
                    LitresPer100Kilometres = table.Column<decimal>(type: "numeric(12,4)", precision: 12, scale: 4, nullable: true),
                    KilometresPerLitre = table.Column<decimal>(type: "numeric(12,4)", precision: 12, scale: 4, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Transactions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Transactions_Statements_StatementId",
                        column: x => x.StatementId,
                        principalSchema: "benefits",
                        principalTable: "Statements",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Usages",
                schema: "benefits",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    StatementId = table.Column<int>(type: "integer", nullable: false),
                    KilometresCovered = table.Column<int>(type: "integer", nullable: false),
                    LitresFuelled = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    AverageLitresPer100Kilometres = table.Column<decimal>(type: "numeric(12,4)", precision: 12, scale: 4, nullable: false),
                    AverageKilometresPerLitre = table.Column<decimal>(type: "numeric(12,4)", precision: 12, scale: 4, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Usages", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Usages_Statements_StatementId",
                        column: x => x.StatementId,
                        principalSchema: "benefits",
                        principalTable: "Statements",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Vehicles",
                schema: "benefits",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    StatementId = table.Column<int>(type: "integer", nullable: false),
                    VehicleDescription = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    RegistrationNumber = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    OpeningOdometer = table.Column<int>(type: "integer", nullable: false),
                    ClosingOdometer = table.Column<int>(type: "integer", nullable: false),
                    DistanceTravelledKilometres = table.Column<int>(type: "integer", nullable: false),
                    TankCapacityLitres = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false),
                    FuelType = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Vehicles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Vehicles_Statements_StatementId",
                        column: x => x.StatementId,
                        principalSchema: "benefits",
                        principalTable: "Statements",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PetrolCards_UserId",
                schema: "benefits",
                table: "PetrolCards",
                column: "UserId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Statements_DocumentId",
                schema: "benefits",
                table: "Statements",
                column: "DocumentId");

            migrationBuilder.CreateIndex(
                name: "IX_Statements_PetrolCardId_StatementMonth",
                schema: "benefits",
                table: "Statements",
                columns: new[] { "PetrolCardId", "StatementMonth" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Transactions_StatementId_TransactionDate",
                schema: "benefits",
                table: "Transactions",
                columns: new[] { "StatementId", "TransactionDate" });

            migrationBuilder.CreateIndex(
                name: "IX_Usages_StatementId",
                schema: "benefits",
                table: "Usages",
                column: "StatementId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Vehicles_StatementId",
                schema: "benefits",
                table: "Vehicles",
                column: "StatementId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Transactions",
                schema: "benefits");

            migrationBuilder.DropTable(
                name: "Usages",
                schema: "benefits");

            migrationBuilder.DropTable(
                name: "Vehicles",
                schema: "benefits");

            migrationBuilder.DropTable(
                name: "Statements",
                schema: "benefits");

            migrationBuilder.DropTable(
                name: "PetrolCards",
                schema: "benefits");
        }
    }
}
