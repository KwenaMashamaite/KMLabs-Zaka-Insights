namespace KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Entities
{
    public class DiscoverySavingsAccountStatement : DiscoveryStatementBase
    {
        public int? NoticePeriodDays { get; set; }
        public decimal? CreditInterestRatePercent { get; set; }
    }
}
