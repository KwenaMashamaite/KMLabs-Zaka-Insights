namespace KMLabs.ZakaInsights.DTOs.Settings;

/// <summary>The available Financial Chat dictation preference for the signed-in account.</summary>
/// <param name="Enabled">Whether this host currently supports dictation.</param>
/// <param name="Mode">The saved review or automatic-send preference key.</param>
public sealed record ChatDictationSettings(bool Enabled, string Mode)
{
    /// <summary>Gets the key for inserting the transcript without sending it.</summary>
    public const string Review = "review";

    /// <summary>Gets the key for sending a successful result from an eligible composer.</summary>
    public const string Send = "send";
}
