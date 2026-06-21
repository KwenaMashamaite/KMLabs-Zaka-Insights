namespace KMLabs.ZakaInsights.DTOs.Financial
{
    public sealed record ZInCreditUtilizationPoint(
        DateTime Date,
        decimal UtilizedAmount,
        decimal CreditLimit,
        decimal? TargetAmount);
}
