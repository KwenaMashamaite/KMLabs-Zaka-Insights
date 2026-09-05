namespace KMLabs.ZakaInsights.DTOs.Savings
{
    public sealed record CreateSavingsGoalRequest(
        string AccountNumber,
        string Name,
        decimal TargetAmount,
        DateTime StartDate,
        DateTime TargetDate);
}
