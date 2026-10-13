using KMLabs.ZakaInsights.Domain.Settings;

namespace KMLabs.ZakaInsights.DTOs.Settings
{
    /// <summary>
    /// Describes the signed-in user's AI preferences and persistent-conversation availability.
    /// </summary>
    /// <param name="PersistentChatHistoryEnabled">Whether permanent chat storage is enabled for the application.</param>
    /// <param name="ChatHistoryRetentionPeriod">How long the signed-in user's conversations are retained.</param>
    /// <param name="FinancialAdvisorEnabled">Whether the signed-in user permits AI-generated financial guidance.</param>
    /// <param name="ExternalResearchEnabled">Whether the signed-in user permits searches of current public information.</param>
    public sealed record AiSettings(
        bool PersistentChatHistoryEnabled,
        ChatHistoryRetentionPeriod ChatHistoryRetentionPeriod,
        bool FinancialAdvisorEnabled,
        bool ExternalResearchEnabled);
}
