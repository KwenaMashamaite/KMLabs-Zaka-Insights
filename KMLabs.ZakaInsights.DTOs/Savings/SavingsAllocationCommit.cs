namespace KMLabs.ZakaInsights.DTOs.Savings
{
    public sealed record SavingsAllocationCommit(
        int Id,
        int GoalId,
        decimal Amount,
        decimal CommittedBalance,
        bool IsAutomatic,
        DateTime CreatedAtUtc,
        IReadOnlyList<SavingsTargetAllocation> Allocations);
}
