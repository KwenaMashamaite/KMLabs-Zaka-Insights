namespace KMLabs.ZakaInsights.Agents.Interfaces;

/// <summary>Converts one validated, temporary Financial Chat recording into editable text.</summary>
public interface IChatDictationProvider
{
    /// <summary>Gets whether the selected deployment can transcribe audio.</summary>
    bool IsAvailable { get; }

    /// <summary>Transcribes a validated PCM WAV stream without storing it in chat history.</summary>
    /// <param name="recording">A bounded WAV recording positioned at its start.</param>
    /// <param name="ct">Stops provider processing when the request is cancelled.</param>
    /// <returns>Recognized text, or empty when no speech was recognized.</returns>
    Task<string> TranscribeAsync(Stream recording, CancellationToken ct);
}
