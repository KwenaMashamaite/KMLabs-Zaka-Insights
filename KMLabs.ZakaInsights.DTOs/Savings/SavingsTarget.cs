namespace KMLabs.ZakaInsights.DTOs.Savings
{
    public sealed record SavingsTarget(
        int Id,
        string AccountNumber,
        string AccountName,
        string Name,
        decimal TargetAmount,
        decimal SavedAmount,
        DateTime CreatedAtUtc,
        DateTime TargetDate);
}
