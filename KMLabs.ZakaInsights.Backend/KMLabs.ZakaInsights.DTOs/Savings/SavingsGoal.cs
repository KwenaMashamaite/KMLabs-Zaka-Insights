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
        decimal OpeningBalance,
        decimal? ClosingBalance,
        decimal AllocationBudget,
        bool AutoCommitAllocations,
        DateTime CreatedAtUtc,
        DateTime? CompletedAtUtc,
        DateTime StartDate,
        DateTime TargetDate,
        IReadOnlyList<SavingsTarget> Targets);
}
