using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace KMLabs.ZakaInsights.DataAccess.Savings.Migrations
{
    /// <inheritdoc />
    public partial class AddedGoals : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "GoalId",
                schema: "savings",
                table: "Targets",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "Goals",
                schema: "savings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    UserId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    AccountNumber = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Goals", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Targets_GoalId",
                schema: "savings",
                table: "Targets",
                column: "GoalId");

            migrationBuilder.CreateIndex(
                name: "IX_Goals_UserId_AccountNumber",
                schema: "savings",
                table: "Goals",
                columns: new[] { "UserId", "AccountNumber" });

            migrationBuilder.AddForeignKey(
                name: "FK_Targets_Goals_GoalId",
                schema: "savings",
                table: "Targets",
                column: "GoalId",
                principalSchema: "savings",
                principalTable: "Goals",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Targets_Goals_GoalId",
                schema: "savings",
                table: "Targets");

            migrationBuilder.DropTable(
                name: "Goals",
                schema: "savings");

            migrationBuilder.DropIndex(
                name: "IX_Targets_GoalId",
                schema: "savings",
                table: "Targets");

            migrationBuilder.DropColumn(
                name: "GoalId",
                schema: "savings",
                table: "Targets");
        }
    }
}
