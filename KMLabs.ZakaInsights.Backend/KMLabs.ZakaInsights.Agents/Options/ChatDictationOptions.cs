namespace KMLabs.ZakaInsights.Agents.Options;

/// <summary>Controls the server-side availability and model for Financial Chat dictation.</summary>
public sealed class ChatDictationOptions
{
    /// <summary>Gets the host configuration section.</summary>
    public const string SectionName = "ChatDictation";

    /// <summary>Gets or sets whether recording transcription is permitted.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Gets or sets the configured transcription model.</summary>
    public string Model { get; set; } = "gpt-transcribe";
}
