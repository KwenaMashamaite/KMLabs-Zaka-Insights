namespace KMLabs.ZakaInsights.DTOs.Agent;

/// <summary>Contains a chat-only transcript for review in the composer.</summary>
/// <param name="Text">The text transcribed from the supplied recording.</param>
public sealed record ChatDictationResult(string Text);
