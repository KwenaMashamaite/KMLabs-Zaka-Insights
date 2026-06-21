namespace KMLabs.ZakaInsights.DTOs.Financial
{
    public sealed record ZInCreditUtilization(
        decimal CreditLimit,
        decimal? TargetPercent,
        IReadOnlyList<ZInCreditUtilizationPoint> Points);
}
