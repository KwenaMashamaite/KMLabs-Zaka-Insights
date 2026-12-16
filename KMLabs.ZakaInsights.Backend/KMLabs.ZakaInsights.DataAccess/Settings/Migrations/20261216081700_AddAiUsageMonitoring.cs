using Microsoft.EntityFrameworkCore.Migrations;

namespace KMLabs.ZakaInsights.DataAccess.Settings.Migrations;

/// <summary>Adds content-free assistant counters and deduplicated provider-project budget thresholds.</summary>
public partial class AddAiUsageMonitoring : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "AiBudgetThreshold",
            schema: "settings",
            columns: table => new
            {
                Provider = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                ProjectId = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                Month = table.Column<DateOnly>(type: "date", nullable: false),
                Threshold = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table => table.PrimaryKey("PK_AiBudgetThreshold", item => new { item.Provider, item.ProjectId, item.Month, item.Threshold }));

        migrationBuilder.CreateTable(
            name: "AiWorkloadUsage",
            schema: "settings",
            columns: table => new
            {
                Day = table.Column<DateOnly>(type: "date", nullable: false),
                Provider = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                Model = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                Workload = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                Requests = table.Column<long>(type: "bigint", nullable: false),
                RequestsWithUsage = table.Column<long>(type: "bigint", nullable: false),
                InputTokens = table.Column<long>(type: "bigint", nullable: false),
                OutputTokens = table.Column<long>(type: "bigint", nullable: false)
            },
            constraints: table => table.PrimaryKey("PK_AiWorkloadUsage", item => new { item.Day, item.Provider, item.Model, item.Workload }));
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "AiBudgetThreshold", schema: "settings");
        migrationBuilder.DropTable(name: "AiWorkloadUsage", schema: "settings");
    }
}
