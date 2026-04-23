namespace KMLabs.ZakaInsights.DataAccess.Banks.Capitec.Entities
{
    public class StatementIssuedSummaryItem
    {
        public int Id { get; set; }

        public int StatementIssuedSummaryId { get; set; }
        public StatementIssuedSummary StatementIssuedSummary { get; set; } = null!;

        public int ClassificationId { get; set; }
        public Classification Classification { get; set; } = null!;

        public decimal Amount { get; set; }
    }
}
