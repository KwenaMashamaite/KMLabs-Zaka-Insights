using KMLabs.ZakaInsights.DataAccess.Settings.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace KMLabs.ZakaInsights.Agents.Services;

/// <summary>Records daily aggregated assistant counters without receiving user identifiers or messages.</summary>
public sealed class AiWorkloadUsageRecorder(IServiceScopeFactory scopes, TimeProvider clock, ILogger<AiWorkloadUsageRecorder> logger)
{
    /// <summary>Records a completed inference and any provider token accounting, without breaking responses if telemetry is unavailable.</summary>
    public async Task RecordAsync(string provider, string model, string workload, UsageDetails? usage, CancellationToken ct)
    {
        if (ct.IsCancellationRequested || provider.Length is < 1 or > 40 || model.Length is < 1 or > 120 ||
            workload.Length is < 1 or > 40)
        {
            return;
        }

        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var database = scope.ServiceProvider.GetRequiredService<SettingsDbContext>();
            var date = DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);
            var input = Math.Max(0L, usage?.InputTokenCount ?? 0);
            var output = Math.Max(0L, usage?.OutputTokenCount ?? 0);
            var known = usage?.InputTokenCount is not null || usage?.OutputTokenCount is not null ? 1L : 0L;
            await database.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO "settings"."AiWorkloadUsage" AS daily
                    ("Day", "Provider", "Model", "Workload", "Requests", "RequestsWithUsage", "InputTokens", "OutputTokens")
                VALUES ({date}, {provider}, {model}, {workload}, 1, {known}, {input}, {output})
                ON CONFLICT ("Day", "Provider", "Model", "Workload") DO UPDATE SET
                    "Requests" = daily."Requests" + EXCLUDED."Requests",
                    "RequestsWithUsage" = daily."RequestsWithUsage" + EXCLUDED."RequestsWithUsage",
                    "InputTokens" = daily."InputTokens" + EXCLUDED."InputTokens",
                    "OutputTokens" = daily."OutputTokens" + EXCLUDED."OutputTokens"
                """, ct);
        }
        catch (Exception exception)
        {
            logger.LogDebug("Assistant usage recording unavailable. ErrorType={ErrorType}", exception.GetType().Name);
        }
    }
}
