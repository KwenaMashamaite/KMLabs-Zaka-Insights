namespace KMLabs.ZakaInsights.DataAccess.Banks.Capitec.Entities
{
    using KMLabs.ZakaInsights.DataAccess.Security;

    public class StatementIssuedSummaryItem
    {
        public int Id { get; set; }

        public int StatementIssuedSummaryId { get; set; }
        public StatementIssuedSummary StatementIssuedSummary { get; set; } = null!;

        public int ClassificationId { get; set; }
        public Classification Classification { get; set; } = null!;

        [Encrypted]
        public decimal Amount { get; set; }
    }
}
