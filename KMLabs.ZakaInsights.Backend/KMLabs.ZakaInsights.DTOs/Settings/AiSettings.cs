using KMLabs.ZakaInsights.Domain.Settings;

namespace KMLabs.ZakaInsights.DTOs.Settings
{
    /// <summary>
    /// Describes the availability and retention policy for persistent AI conversations.
    /// </summary>
    /// <param name="PersistentChatHistoryEnabled">Whether permanent chat storage is enabled for the application.</param>
    /// <param name="ChatHistoryRetentionPeriod">How long the signed-in user's conversations are retained.</param>
    public sealed record AiSettings(
        bool PersistentChatHistoryEnabled,
        ChatHistoryRetentionPeriod ChatHistoryRetentionPeriod);
}
