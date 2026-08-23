namespace KMLabs.ZakaInsights.DTOs.Savings
{
    public sealed record UpdateSavingsTargetRequest(
        string AccountNumber,
        string Name,
        decimal TargetAmount,
        DateTime TargetDate);
}
