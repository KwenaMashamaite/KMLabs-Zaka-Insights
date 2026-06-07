namespace KMLabs.ZakaInsights.DTOs.Savings
{
    public sealed record SavingsTarget(
        int Id,
        string Name,
        decimal TargetAmount,
        decimal SavedAmount,
        DateTime TargetDate);
}
