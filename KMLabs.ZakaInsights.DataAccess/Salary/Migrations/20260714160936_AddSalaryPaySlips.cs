using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace KMLabs.ZakaInsights.DataAccess.Salary.Migrations
{
    /// <inheritdoc />
    public partial class AddSalaryPaySlips : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "salary");

            migrationBuilder.CreateTable(
                name: "PaySlipItemTypes",
                schema: "salary",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PaySlipItemTypes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PaySlips",
                schema: "salary",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    UserId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Provider = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    SalaryMonth = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CostToCompany = table.Column<decimal>(type: "numeric", nullable: false),
                    GrossPay = table.Column<decimal>(type: "numeric", nullable: false),
                    TotalDeductions = table.Column<decimal>(type: "numeric", nullable: false),
                    NettPay = table.Column<decimal>(type: "numeric", nullable: false),
                    UploadedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PaySlips", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PaySlipItems",
                schema: "salary",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    PaySlipId = table.Column<int>(type: "integer", nullable: false),
                    PaySlipItemTypeId = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Amount = table.Column<decimal>(type: "numeric", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PaySlipItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PaySlipItems_PaySlipItemTypes_PaySlipItemTypeId",
                        column: x => x.PaySlipItemTypeId,
                        principalSchema: "salary",
                        principalTable: "PaySlipItemTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PaySlipItems_PaySlips_PaySlipId",
                        column: x => x.PaySlipId,
                        principalSchema: "salary",
                        principalTable: "PaySlips",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                schema: "salary",
                table: "PaySlipItemTypes",
                columns: new[] { "Id", "Description", "Name" },
                values: new object[,]
                {
                    { 1, "Cost to company line items", "Cost to company" },
                    { 2, "Earnings line items", "Earnings" },
                    { 3, "Deductions line items", "Deductions" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_PaySlipItems_PaySlipId",
                schema: "salary",
                table: "PaySlipItems",
                column: "PaySlipId");

            migrationBuilder.CreateIndex(
                name: "IX_PaySlipItems_PaySlipItemTypeId",
                schema: "salary",
                table: "PaySlipItems",
                column: "PaySlipItemTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_PaySlips_UserId_Provider_SalaryMonth",
                schema: "salary",
                table: "PaySlips",
                columns: new[] { "UserId", "Provider", "SalaryMonth" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PaySlipItems",
                schema: "salary");

            migrationBuilder.DropTable(
                name: "PaySlipItemTypes",
                schema: "salary");

            migrationBuilder.DropTable(
                name: "PaySlips",
                schema: "salary");
        }
    }
}
