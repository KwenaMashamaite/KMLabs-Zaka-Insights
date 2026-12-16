namespace KMLabs.ZakaInsights.DTOs.Settings;

/// <summary>The account's approval choice; manual remains the default.</summary>
/// <param name="Mode">The exact supported key, manual or auto.</param>
public sealed record FinancialChatWriteApprovalSettings(string Mode);
