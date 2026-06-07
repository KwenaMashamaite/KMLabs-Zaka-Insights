namespace KMLabs.ZakaInsights.DTOs.Savings
{
    public sealed record CreateSavingsTargetRequest(
        string Name,
        decimal TargetAmount,
        decimal SavedAmount,
        DateTime TargetDate);
}
