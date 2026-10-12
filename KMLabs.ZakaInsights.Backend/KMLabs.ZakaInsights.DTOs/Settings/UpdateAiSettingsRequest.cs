using KMLabs.ZakaInsights.Domain.Settings;

namespace KMLabs.ZakaInsights.DTOs.Settings
{
    /// <summary>
    /// Requests a change to the signed-in user's AI conversation retention policy.
    /// </summary>
    /// <param name="ChatHistoryRetentionPeriod">The requested retention period.</param>
    public sealed record UpdateAiSettingsRequest(
        ChatHistoryRetentionPeriod ChatHistoryRetentionPeriod);
}
