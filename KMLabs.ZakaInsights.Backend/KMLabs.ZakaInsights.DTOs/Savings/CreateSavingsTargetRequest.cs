namespace KMLabs.ZakaInsights.DTOs.Savings
{
    public sealed record CreateSavingsTargetRequest(
        string AccountNumber,
        int GoalId,
        string Name,
        decimal TargetAmount,
        DateTime TargetDate,
        bool DuplicateForRemainingMonths = false);
}
