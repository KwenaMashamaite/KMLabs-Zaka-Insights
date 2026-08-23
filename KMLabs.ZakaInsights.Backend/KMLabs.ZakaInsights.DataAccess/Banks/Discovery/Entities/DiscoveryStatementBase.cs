namespace KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Entities
{
    using KMLabs.ZakaInsights.DataAccess.Security;

    public abstract class DiscoveryStatementBase
    {
        public int Id { get; set; }

        public int AccountId { get; set; }
        public DiscoveryAccount Account { get; set; } = null!;

        public string Name { get; set; } = null!;

        public DateTime StatementDate { get; set; }
        public DateTime CreatedAtUtc { get; set; }
        public int? DocumentId { get; set; }

        public DateTime PeriodFrom { get; set; }
        public DateTime PeriodTo { get; set; }

        [Encrypted]
        public decimal OpeningBalance { get; set; }
        [Encrypted]
        public decimal ClosingBalance { get; set; }

        public ICollection<DiscoveryTransaction> Transactions { get; set; }
            = new List<DiscoveryTransaction>();
    }
}
