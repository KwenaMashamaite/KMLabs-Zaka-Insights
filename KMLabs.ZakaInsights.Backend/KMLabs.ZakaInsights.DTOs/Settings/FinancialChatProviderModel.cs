namespace KMLabs.ZakaInsights.DTOs.Settings;

/// <summary>A supported non-secret model choice and the reasoning levels it accepts.</summary>
/// <param name="Provider">The provider key.</param>
/// <param name="Model">The catalog model key.</param>
/// <param name="Label">The administrator-visible model name.</param>
/// <param name="ReasoningOptions">The valid optional reasoning keys.</param>
public sealed record FinancialChatProviderModel(string Provider, string Model, string Label, IReadOnlyList<string> ReasoningOptions);
