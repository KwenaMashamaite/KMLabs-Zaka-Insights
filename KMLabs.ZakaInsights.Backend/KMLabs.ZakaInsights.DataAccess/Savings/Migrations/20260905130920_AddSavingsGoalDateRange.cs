using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KMLabs.ZakaInsights.DataAccess.Savings.Migrations
{
    /// <inheritdoc />
    public partial class AddSavingsGoalDateRange : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "StartDate",
                schema: "savings",
                table: "Goals",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.Sql(
                "UPDATE savings.\"Goals\" SET \"StartDate\" = date_trunc('month', \"TargetDate\") WHERE \"StartDate\" IS NULL;");

            migrationBuilder.AlterColumn<DateTime>(
                name: "StartDate",
                schema: "savings",
                table: "Goals",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "StartDate",
                schema: "savings",
                table: "Goals");
        }
    }
}
