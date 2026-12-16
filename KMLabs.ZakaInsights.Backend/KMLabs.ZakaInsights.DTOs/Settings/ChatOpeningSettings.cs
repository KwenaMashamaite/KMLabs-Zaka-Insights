namespace KMLabs.ZakaInsights.DTOs.Settings;

/// <summary>Describes how the signed-in account opens Financial Chat.</summary>
/// <param name="Mode">The explicit preference, or app-default behavior for an account without a preference.</param>
/// <param name="PersistentHistoryEnabled">Whether the host retains conversations to reopen.</param>
public sealed record ChatOpeningSettings(string Mode, bool PersistentHistoryEnabled)
{
    /// <summary>Gets the compatibility key for accounts that have not set a preference.</summary>
    public const string AppDefault = "default";

    /// <summary>Gets the key for starting a new chat.</summary>
    public const string NewChat = "new";

    /// <summary>Gets the key for reopening the most recent retained chat.</summary>
    public const string LastChat = "last";
}
