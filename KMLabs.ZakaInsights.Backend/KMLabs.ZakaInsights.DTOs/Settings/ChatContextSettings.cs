namespace KMLabs.ZakaInsights.DTOs.Settings;

/// <summary>Describes the configured and effective Financial Chat context settings.</summary>
/// <param name="Enabled">Whether administrators allow a non-default strategy.</param>
/// <param name="SelectedStrategyKey">The account's recognized saved selection.</param>
/// <param name="EffectiveStrategyKey">The strategy currently applied to new turns.</param>
/// <param name="AvailableStrategies">Strategies that can currently be saved.</param>
public sealed record ChatContextSettings(
    bool Enabled,
    string SelectedStrategyKey,
    string EffectiveStrategyKey,
    IReadOnlyList<ChatContextStrategyOption> AvailableStrategies);
