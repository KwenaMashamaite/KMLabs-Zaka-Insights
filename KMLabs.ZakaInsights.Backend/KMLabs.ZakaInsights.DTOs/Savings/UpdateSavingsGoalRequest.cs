namespace KMLabs.ZakaInsights.DTOs.Savings
{
    public sealed record UpdateSavingsGoalRequest(
        string Name,
        decimal TargetAmount,
        DateTime StartDate,
        DateTime TargetDate);
}
