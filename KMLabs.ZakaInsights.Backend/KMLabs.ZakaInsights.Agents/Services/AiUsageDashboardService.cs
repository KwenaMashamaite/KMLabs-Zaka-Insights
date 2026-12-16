using KMLabs.ZakaInsights.Agents.Interfaces;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Agents.Options;
using KMLabs.ZakaInsights.DataAccess.Settings.Context;
using KMLabs.ZakaInsights.DTOs.Settings;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace KMLabs.ZakaInsights.Agents.Services;

/// <summary>Separates providers' billed project activity from this application's content-free workload counts.</summary>
public sealed class AiUsageDashboardService(SettingsDbContext database, IUserSettingsService settings, FinancialChatProviderCatalog catalog,
    IEnumerable<IAiUsageProvider> providers, IOptions<OpenAiUsageOptions> options, TimeProvider clock,
    ILogger<AiUsageDashboardService> logger)
{
    /// <summary>Gets the requested bounded period and current UTC budget monitoring status.</summary>
    public async Task<AiUsageDashboard> GetAsync(int days, CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);
        var until = today.AddDays(1);
        var from = until.AddDays(-Math.Clamp(days, 1, 31));
        var month = new DateOnly(today.Year, today.Month, 1);
        var active = catalog.Describe(await settings.GetFinancialChatProviderOverrideAsync(ct)).Effective;
        var key = active.Provider ?? "Unknown";
        var adapter = providers.SingleOrDefault(provider => provider.Key.Equals(key, StringComparison.OrdinalIgnoreCase));
        var providerReport = adapter is null ? new AiUsageProviderReport(key, "Unavailable", null, "unsupported", null, null, []) :
            await adapter.GetAsync(from, until, includeUsage: true, ct);
        var local = await database.AiWorkloadUsage.AsNoTracking()
            .Where(item => item.Day >= from && item.Day < until)
            .GroupBy(item => new { item.Provider, item.Model, item.Workload })
            .Select(group => new AiUsageWorkloadPoint(group.Key.Provider, group.Key.Model, group.Key.Workload,
                group.Sum(item => item.Requests), group.Sum(item => item.RequestsWithUsage),
                group.Sum(item => item.InputTokens), group.Sum(item => item.OutputTokens)))
            .OrderBy(item => item.Provider).ThenBy(item => item.Model).ThenBy(item => item.Workload)
            .ToListAsync(ct);
        var budget = await CheckBudgetAsync(adapter, providerReport, month, from, until, ct);
        return new(from, until, providerReport, local, budget);
    }

    private async Task<AiUsageBudgetStatus> CheckBudgetAsync(IAiUsageProvider? adapter, AiUsageProviderReport report,
        DateOnly month, DateOnly from, DateOnly until, CancellationToken ct)
    {
        var config = options.Value;
        var budget = config.MonthlyBudgetUsd is > 0 and <= 100_000_000m ? config.MonthlyBudgetUsd : null;
        if (adapter is null || !adapter.Key.Equals("OpenAI", StringComparison.OrdinalIgnoreCase) ||
            budget is null || string.IsNullOrWhiteSpace(report.ProjectId))
        {
            return new(null, null, null, [], "Unknown or unsupported");
        }

        var monthly = from == month ? report : await adapter.GetAsync(month, until, includeUsage: false, ct);
        if (monthly.ProjectId != report.ProjectId || !string.Equals(monthly.Currency, "USD", StringComparison.Ordinal) ||
            monthly.ReportedCost is not >= 0m)
        {
            return new(budget, null, null, [], "Unknown or unsupported");
        }

        var percent = decimal.Round(monthly.ReportedCost.Value / budget.Value * 100m, 2);
        var outstanding = (config.Thresholds ?? []).Where(level => level is > 0 and <= 100 && percent >= level)
            .Distinct().OrderBy(level => level).ToArray();
        try
        {
            foreach (var threshold in outstanding)
            {
                await database.Database.ExecuteSqlInterpolatedAsync($"""
                    INSERT INTO "settings"."AiBudgetThreshold" ("Provider", "ProjectId", "Month", "Threshold")
                    VALUES ({adapter.Key}, {report.ProjectId}, {month}, {threshold})
                    ON CONFLICT ("Provider", "ProjectId", "Month", "Threshold") DO NOTHING
                    """, ct);
            }
        }
        catch (Exception exception) when (!ct.IsCancellationRequested)
        {
            logger.LogWarning("Assistant budget thresholds could not be recorded. ErrorType={ErrorType}", exception.GetType().Name);
            outstanding = [];
        }

        return new(budget, monthly.ReportedCost, percent, outstanding, "Unknown or unsupported");
    }
}
