using KMLabs.ZakaInsights.Domain.Settings;

namespace KMLabs.ZakaInsights.DTOs.Settings
{
    /// <summary>
    /// Requests changes to the signed-in user's AI preferences.
    /// </summary>
    /// <param name="ChatHistoryRetentionPeriod">The requested retention period.</param>
    /// <param name="FinancialAdvisorEnabled">Whether AI-generated financial guidance should be available.</param>
    public sealed record UpdateAiSettingsRequest(
        ChatHistoryRetentionPeriod ChatHistoryRetentionPeriod,
        bool FinancialAdvisorEnabled);
}
