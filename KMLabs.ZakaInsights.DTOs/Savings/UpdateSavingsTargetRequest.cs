namespace KMLabs.ZakaInsights.DTOs.Savings
{
    public sealed record UpdateSavingsTargetRequest(
        string Name,
        decimal TargetAmount,
        decimal SavedAmount,
        DateTime TargetDate);
}
