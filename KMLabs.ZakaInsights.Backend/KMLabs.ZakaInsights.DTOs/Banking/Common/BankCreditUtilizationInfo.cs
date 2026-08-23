namespace KMLabs.ZakaInsights.DTOs.Banking.Common
{
    public sealed record BankCreditUtilizationInfo(
        decimal CreditLimit,
        decimal? TargetPercent,
        IReadOnlyList<BankCreditUtilizationPoint> Points);
}
