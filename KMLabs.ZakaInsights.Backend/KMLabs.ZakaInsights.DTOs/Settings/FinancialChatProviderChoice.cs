namespace KMLabs.ZakaInsights.DTOs.Settings;

/// <summary>A non-secret provider, model, and optional reasoning selection.</summary>
/// <param name="Provider">A supported provider key, or null to follow host configuration.</param>
/// <param name="Model">A catalog model identifier.</param>
/// <param name="Reasoning">A supported reasoning key, or null to use the model default.</param>
public sealed record FinancialChatProviderChoice(string? Provider, string? Model, string? Reasoning);
