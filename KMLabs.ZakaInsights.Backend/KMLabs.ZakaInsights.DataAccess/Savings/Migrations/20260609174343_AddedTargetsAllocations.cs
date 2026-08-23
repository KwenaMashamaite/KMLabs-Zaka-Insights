using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace KMLabs.ZakaInsights.DataAccess.Savings.Migrations
{
    /// <inheritdoc />
    public partial class AddedTargetsAllocations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "AutoCommitAllocations",
                schema: "savings",
                table: "Goals",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "AllocationCommits",
                schema: "savings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    GoalId = table.Column<int>(type: "integer", nullable: false),
                    UserId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    AccountNumber = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    CommittedBalance = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    IsAutomatic = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AllocationCommits", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AllocationCommits_Goals_GoalId",
                        column: x => x.GoalId,
                        principalSchema: "savings",
                        principalTable: "Goals",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Allocations",
                schema: "savings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    CommitId = table.Column<int>(type: "integer", nullable: false),
                    TargetId = table.Column<int>(type: "integer", nullable: false),
                    UserId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Allocations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Allocations_AllocationCommits_CommitId",
                        column: x => x.CommitId,
                        principalSchema: "savings",
                        principalTable: "AllocationCommits",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Allocations_Targets_TargetId",
                        column: x => x.TargetId,
                        principalSchema: "savings",
                        principalTable: "Targets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AllocationCommits_GoalId",
                schema: "savings",
                table: "AllocationCommits",
                column: "GoalId");

            migrationBuilder.CreateIndex(
                name: "IX_AllocationCommits_UserId_GoalId",
                schema: "savings",
                table: "AllocationCommits",
                columns: new[] { "UserId", "GoalId" });

            migrationBuilder.CreateIndex(
                name: "IX_Allocations_CommitId",
                schema: "savings",
                table: "Allocations",
                column: "CommitId");

            migrationBuilder.CreateIndex(
                name: "IX_Allocations_TargetId",
                schema: "savings",
                table: "Allocations",
                column: "TargetId");

            migrationBuilder.CreateIndex(
                name: "IX_Allocations_UserId_TargetId",
                schema: "savings",
                table: "Allocations",
                columns: new[] { "UserId", "TargetId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Allocations",
                schema: "savings");

            migrationBuilder.DropTable(
                name: "AllocationCommits",
                schema: "savings");

            migrationBuilder.DropColumn(
                name: "AutoCommitAllocations",
                schema: "savings",
                table: "Goals");
        }
    }
}
