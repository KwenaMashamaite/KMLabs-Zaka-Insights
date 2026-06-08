namespace KMLabs.ZakaInsights.DTOs.Savings
{
    public sealed record SavingsGoal(
        int Id,
        string AccountNumber,
        string AccountName,
        string Name,
        string Status,
        decimal TargetAmount,
        decimal SavedAmount,
        DateTime CreatedAtUtc,
        IReadOnlyList<SavingsTarget> Targets);
}
