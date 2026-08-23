namespace KMLabs.ZakaInsights.DataAccess.Banks.Capitec.Entities
{
    using KMLabs.ZakaInsights.DataAccess.Security;

    public class Statement
    {
        public int Id { get; set; }

        public int AccountId { get; set; }
        public Account Account { get; set; } = null!;

        public DateTime FromDate { get; set; }
        public DateTime ToDate { get; set; }
        public DateTime PrintDate { get; set; }
        public DateTime CreatedAtUtc { get; set; }
        public int? DocumentId { get; set; }

        [Encrypted]
        public decimal OpeningBalance { get; set; }
        [Encrypted]
        public decimal ClosingBalance { get; set; }
        [Encrypted]
        public decimal AvailableBalance { get; set; }

        public ICollection<Transaction> Transactions { get; set; } = new List<Transaction>();
        public ICollection<StatementIssuedSummary> IssuedSummaries { get; set; } = new List<StatementIssuedSummary>();
    }
}
