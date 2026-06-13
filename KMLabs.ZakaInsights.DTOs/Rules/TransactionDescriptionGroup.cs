namespace KMLabs.ZakaInsights.DTOs.Rules
{
    public sealed record TransactionDescriptionGroup(
        string Category,
        IReadOnlyList<string> Descriptions);
}
