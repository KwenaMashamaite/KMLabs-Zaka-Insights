using KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Enums;

namespace KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Entities
{
    using KMLabs.ZakaInsights.DataAccess.Security;

    public class DiscoveryTransaction
    {
        public int Id { get; set; }

        public int StatementId { get; set; }
        public DiscoveryStatementBase Statement { get; set; } = null!;

        public DateTime Date { get; set; }

        public string? CardNumberMasked { get; set; }

        public int? TransactionTypeId { get; set; }
        public DiscoveryTransactionType? TransactionType { get; set; }

        public string Type { get; set; } = string.Empty;
        public string? TypeOverride { get; set; }

        public string Details { get; set; } = string.Empty;
        public string? DetailsOverride { get; set; }

        public DiscoveryTransactionImportSource ImportSource { get; set; }
            = DiscoveryTransactionImportSource.statementFile;

        [Encrypted]
        public decimal Amount { get; set; }
        public bool IsCredit { get; set; }
    }
}
