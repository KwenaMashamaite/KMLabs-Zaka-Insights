using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

namespace KMLabs.ZakaInsights.DataAccess.Chat.Migrations;

/// <summary>Adds normalized sub-area and operation grants without discarding prior saved permissions.</summary>
public partial class NormalizeAgentToolPermissions : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "AgentToolPermissions",
            schema: "chat",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                OwnerUserId = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                CapabilityKey = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                SubAreaKey = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                CanRead = table.Column<bool>(type: "boolean", nullable: false),
                CanWrite = table.Column<bool>(type: "boolean", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table => table.PrimaryKey("PK_AgentToolPermissions", row => row.Id));

        migrationBuilder.CreateTable(
            name: "AgentToolOperationPermissions",
            schema: "chat",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                OwnerUserId = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                CapabilityKey = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                SubAreaKey = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                OperationKey = table.Column<string>(type: "character varying(96)", maxLength: 96, nullable: false),
                IsAllowed = table.Column<bool>(type: "boolean", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table => table.PrimaryKey("PK_AgentToolOperationPermissions", row => row.Id));

        migrationBuilder.CreateIndex(
            name: "IX_AgentToolPermissions_OwnerUserId_CapabilityKey_SubAreaKey",
            schema: "chat",
            table: "AgentToolPermissions",
            columns: new[] { "OwnerUserId", "CapabilityKey", "SubAreaKey" },
            unique: true);
        migrationBuilder.CreateIndex(
            name: "IX_AgentToolOperationPermissions_OwnerUserId_CapabilityKey_Sub~",
            schema: "chat",
            table: "AgentToolOperationPermissions",
            columns: new[] { "OwnerUserId", "CapabilityKey", "SubAreaKey", "OperationKey" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable("AgentToolOperationPermissions", schema: "chat");
        migrationBuilder.DropTable("AgentToolPermissions", schema: "chat");
    }
}
