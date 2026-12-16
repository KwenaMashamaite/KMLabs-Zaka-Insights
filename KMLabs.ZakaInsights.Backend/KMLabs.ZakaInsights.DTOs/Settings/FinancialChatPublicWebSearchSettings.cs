namespace KMLabs.ZakaInsights.DTOs.Settings;

/// <summary>The owner's opt-in preference for public web search in interactive Financial Chat.</summary>
/// <param name="Enabled">Whether the owner has enabled public web search.</param>
public sealed record FinancialChatPublicWebSearchSettings(bool Enabled);
