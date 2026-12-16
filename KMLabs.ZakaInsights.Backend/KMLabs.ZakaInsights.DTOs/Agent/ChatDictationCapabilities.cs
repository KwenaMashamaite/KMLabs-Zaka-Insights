namespace KMLabs.ZakaInsights.DTOs.Agent;

/// <summary>Describes whether chat dictation is available and its maximum recording duration.</summary>
/// <param name="Enabled">Whether a configured transcription provider can accept recordings.</param>
/// <param name="MaximumSeconds">The maximum accepted duration in seconds.</param>
/// <param name="AutoSend">Whether the account has opted into sending a successful dictation automatically.</param>
public sealed record ChatDictationCapabilities(bool Enabled, int MaximumSeconds, bool AutoSend = false);
