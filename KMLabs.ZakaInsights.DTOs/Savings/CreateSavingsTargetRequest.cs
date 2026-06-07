namespace KMLabs.ZakaInsights.DTOs.Savings
{
    public sealed record CreateSavingsTargetRequest(
        string AccountNumber,
        string Name,
        decimal TargetAmount,
        DateTime TargetDate);
}
