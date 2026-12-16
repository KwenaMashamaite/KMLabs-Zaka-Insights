namespace KMLabs.ZakaInsights.DTOs.Settings;

/// <summary>The saved manual decision style and whether it is currently active.</summary>
/// <param name="Mode">Individual or bulk.</param>
/// <param name="ManualApprovalEnabled">Whether Auto approve is off.</param>
public sealed record FinancialChatWriteDecisionSettings(string Mode, bool ManualApprovalEnabled = true);
