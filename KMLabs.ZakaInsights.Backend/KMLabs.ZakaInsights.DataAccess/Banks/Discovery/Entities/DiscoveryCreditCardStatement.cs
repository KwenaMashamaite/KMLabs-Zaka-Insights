namespace KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Entities
{
    using KMLabs.ZakaInsights.DataAccess.Security;

    public class DiscoveryCreditCardStatement : DiscoveryStatementBase
    {
        [Encrypted]
        public decimal CreditLimit { get; set; }
        [Encrypted]
        public decimal MinimumAmountDue { get; set; }
        [Encrypted]
        public decimal FullPaymentDue { get; set; }
        public DateTime PaymentDate { get; set; }
    }
}
