namespace KMLabs.ZakaInsights.DTOs.Savings
{
    public sealed record CommitSavingsAllocationRequest(
        bool UseAutomaticAllocation,
        bool AutoCommitAllocations,
        IReadOnlyList<SavingsTargetAllocation> Allocations);
}
