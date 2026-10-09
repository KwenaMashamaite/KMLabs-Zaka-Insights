using KMLabs.ZakaInsights.Domain.Financial;

namespace KMLabs.ZakaInsights.DTOs.Financial
{
    /// <summary>Describes a built-in transfer rule implemented by the application.</summary>
    public sealed record ZInSystemTransferRule(
        string Key,
        string Name,
        string Provider,
        TransferRuleType Type,
        string SourcePattern,
        string DestinationPattern,
        string MatchRequirements,
        bool IsEnabled);
}
