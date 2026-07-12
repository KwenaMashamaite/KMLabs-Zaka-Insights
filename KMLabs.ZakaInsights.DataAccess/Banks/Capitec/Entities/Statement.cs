namespace KMLabs.ZakaInsights.DataAccess.Banks.Capitec.Entities
{
    public class Statement
    {
        public int Id { get; set; }

        public int AccountId { get; set; }
        public Account Account { get; set; } = null!;

        public DateTime FromDate { get; set; }
        public DateTime ToDate { get; set; }
        public DateTime PrintDate { get; set; }
        public DateTime CreatedAtUtc { get; set; }

        public decimal OpeningBalance { get; set; }
        public decimal ClosingBalance { get; set; }
        public decimal AvailableBalance { get; set; }

        public ICollection<Transaction> Transactions { get; set; } = new List<Transaction>();
        public ICollection<StatementIssuedSummary> IssuedSummaries { get; set; } = new List<StatementIssuedSummary>();
    }
}
