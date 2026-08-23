using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace KMLabs.ZakaInsights.DataAccess.Categorization.Migrations
{
    /// <inheritdoc />
    public partial class AddSharedCustomTransactionCategories : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CustomTransactionCategories",
                schema: "categorization",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    UserId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    Name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CustomTransactionCategories", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CustomTransactionCategories_UserId_Name",
                schema: "categorization",
                table: "CustomTransactionCategories",
                columns: new[] { "UserId", "Name" },
                unique: true);

            migrationBuilder.Sql(
                """
                INSERT INTO categorization."CustomTransactionCategories"
                    ("UserId", "Name", "CreatedAtUtc", "UpdatedAtUtc")
                SELECT DISTINCT ON (categories."UserId", LOWER(categories."Name"))
                    categories."UserId", categories."Name", NOW(), NOW()
                FROM
                (
                    SELECT classification."UserId", LEFT(classification."Name", 150) AS "Name"
                    FROM capitec."Classifications" classification
                    WHERE classification."UserId" IS NOT NULL
                      AND NOT EXISTS
                      (
                          SELECT 1
                          FROM capitec."Transactions" transaction
                          WHERE transaction."ClassificationId" = classification."Id"
                            AND transaction."ParentTransactionId" IS NULL
                      )
                    UNION
                    SELECT transaction_type."UserId", LEFT(transaction_type."Name", 150) AS "Name"
                    FROM discovery."TransactionTypes" transaction_type
                    WHERE transaction_type."UserId" IS NOT NULL
                      AND NOT EXISTS
                      (
                          SELECT 1
                          FROM discovery."Transactions" transaction
                          WHERE transaction."TransactionTypeId" = transaction_type."Id"
                            AND transaction."ParentTransactionId" IS NULL
                      )
                ) categories
                WHERE categories."Name" <> ''
                ORDER BY categories."UserId", LOWER(categories."Name"), categories."Name"
                ON CONFLICT ("UserId", "Name") DO NOTHING;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CustomTransactionCategories",
                schema: "categorization");
        }
    }
}
