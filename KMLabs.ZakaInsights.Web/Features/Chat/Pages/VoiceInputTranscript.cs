namespace KMLabs.ZakaInsights.Web.Features.Chat.Pages;

/// <summary>Describes the transcript and behavior captured for one successful voice input.</summary>
/// <param name="Text">The editable recognized text.</param>
/// <param name="AutoSend">Whether the user opted into automatic sending at capture start.</param>
public sealed record VoiceInputTranscript(string Text, bool AutoSend);
