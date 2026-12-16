using KMLabs.ZakaInsights.DataAccess.Settings.Context;
using KMLabs.ZakaInsights.DataAccess.Settings.Entities;
using KMLabs.ZakaInsights.DTOs.Settings;
using Microsoft.EntityFrameworkCore;

namespace KMLabs.ZakaInsights.Agents.Services;

/// <summary>Persists and resolves the non-secret global override for new interactive chat runs.</summary>
public sealed class FinancialChatProviderSettingsService(SettingsDbContext database, FinancialChatProviderCatalog catalog)
{
    /// <summary>Gets the current catalog and effective model, retaining safe host defaults when a saved override becomes invalid.</summary>
    public async Task<FinancialChatProviderSettings> GetAsync(CancellationToken ct)
    {
        var row = await database.FinancialChatProviderSettings.AsNoTracking().SingleOrDefaultAsync(item => item.Id == 1, ct);
        var saved = row is null ? null : new FinancialChatProviderChoice(row.Provider, row.Model, row.Reasoning);
        return new(saved is not null && catalog.IsSupported(saved) ? saved : catalog.Host, saved, catalog.GetModels());
    }

    /// <summary>Validates a selection before changing any setting. All-null resets to host configuration.</summary>
    public async Task<FinancialChatProviderSettings?> SaveAsync(FinancialChatProviderChoice request, CancellationToken ct)
    {
        var reset = request is { Provider: null, Model: null, Reasoning: null };
        if (!reset && !catalog.IsSupported(request))
        {
            return null;
        }

        var row = await database.FinancialChatProviderSettings.SingleOrDefaultAsync(item => item.Id == 1, ct);
        if (reset)
        {
            if (row is not null) database.FinancialChatProviderSettings.Remove(row);
        }
        else
        {
            if (row is null)
            {
                row = new FinancialChatProviderSetting { Id = 1 };
                database.FinancialChatProviderSettings.Add(row);
            }

            row.Provider = request.Provider!;
            row.Model = request.Model!;
            row.Reasoning = request.Reasoning;
        }

        await database.SaveChangesAsync(ct);
        return await GetAsync(ct);
    }
}
