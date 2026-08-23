namespace KMLabs.ZakaInsights.DataAccess.Banks.Capitec.Entities
{
    using KMLabs.ZakaInsights.DataAccess.Security;

    public class StatementIssuedSummary
    {
        public int Id { get; set; }

        public int StatementId { get; set; }
        public Statement Statement { get; set; } = null!;

        public int SummaryGroupId { get; set; }
        public SummaryGroup SummaryGroup { get; set; } = null!;

        [Encrypted]
        public decimal Total { get; set; }

        public ICollection<StatementIssuedSummaryItem> Items { get; set; } = new List<StatementIssuedSummaryItem>();
    }
}
