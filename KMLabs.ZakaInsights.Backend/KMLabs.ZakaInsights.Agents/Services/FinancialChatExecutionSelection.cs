using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.DTOs.Settings;
using Microsoft.Extensions.Logging;

namespace KMLabs.ZakaInsights.Agents.Services;

/// <summary>Holds the validated interactive override for one request only; non-interactive requests continue using host defaults.</summary>
public sealed class FinancialChatExecutionSelection(IUserSettingsService settings, FinancialChatProviderCatalog catalog,
    ILogger<FinancialChatExecutionSelection> logger)
{
    /// <summary>Gets the validated interactive override, or null to follow the host defaults.</summary>
    public FinancialChatProviderChoice? Current { get; private set; }

    /// <summary>Gets whether this request is an interactive chat turn, even when using host defaults.</summary>
    public bool IsInteractiveTurn { get; private set; }

    /// <summary>Reads a fresh setting for the next interactive turn.</summary>
    public async Task LoadAsync(CancellationToken ct)
    {
        Current = null;
        IsInteractiveTurn = true;
        try
        {
            var saved = await settings.GetFinancialChatProviderOverrideAsync(ct);
            if (saved is not null && catalog.IsSupported(saved))
            {
                Current = saved;
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogWarning("Financial Chat provider settings unavailable; using host configuration. ErrorType={ErrorType}",
                exception.GetType().Name);
        }
    }
}
