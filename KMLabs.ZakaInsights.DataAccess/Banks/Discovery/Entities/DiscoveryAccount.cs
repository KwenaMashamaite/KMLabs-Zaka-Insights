using KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Enums;

namespace KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Entities
{
    public class DiscoveryAccount
    {
        public int Id { get; set; }

        public string AccountNumber { get; set; } = null!;

        public DiscoveryAccountType AccountType { get; set; }

        public ICollection<DiscoveryCreditCardStatement> CreditCardStatements { get; set; }
            = new List<DiscoveryCreditCardStatement>();

        public ICollection<DiscoveryTransactionAccountStatement> TransactionAccountStatements { get; set; }
            = new List<DiscoveryTransactionAccountStatement>();
    }
}
