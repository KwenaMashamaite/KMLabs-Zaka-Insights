namespace KMLabs.ZakaInsights.Web.Features.Chat.Pages;

/// <summary>Contains browser microphone status without any audio content.</summary>
/// <param name="Stage">The local recording phase.</param>
/// <param name="Seconds">Elapsed captured speech time.</param>
public sealed record VoiceCaptureStatus(string Stage, int Seconds);
