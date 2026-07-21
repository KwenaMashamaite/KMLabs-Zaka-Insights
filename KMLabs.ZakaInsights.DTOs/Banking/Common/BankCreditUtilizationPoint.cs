namespace KMLabs.ZakaInsights.DTOs.Banking.Common
{
    public sealed record BankCreditUtilizationPoint(DateTime Date, decimal UtilizedAmount, decimal? CreditLimit = null);
}
