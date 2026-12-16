namespace KMLabs.ZakaInsights.DTOs.Settings;

/// <summary>Shows the effective configuration, saved override and supported options without host secrets.</summary>
/// <param name="Effective">The currently effective provider, model and effort.</param>
/// <param name="Saved">The saved override, or null when using host configuration.</param>
/// <param name="Models">The non-secret model catalog.</param>
public sealed record FinancialChatProviderSettings(FinancialChatProviderChoice Effective, FinancialChatProviderChoice? Saved,
    IReadOnlyList<FinancialChatProviderModel> Models);
