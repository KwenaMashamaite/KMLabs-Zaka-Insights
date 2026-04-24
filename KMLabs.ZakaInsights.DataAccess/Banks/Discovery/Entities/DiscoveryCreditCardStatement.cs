namespace KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Entities
{
    public class DiscoveryCreditCardStatement : DiscoveryStatementBase
    {
        public decimal CreditLimit { get; set; }
        public decimal MinimumAmountDue { get; set; }
        public decimal FullPaymentDue { get; set; }
        public DateTime PaymentDate { get; set; }
    }
}
