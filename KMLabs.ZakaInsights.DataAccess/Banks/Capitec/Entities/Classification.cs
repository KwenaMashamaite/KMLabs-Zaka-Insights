namespace KMLabs.ZakaInsights.DataAccess.Banks.Capitec.Entities
{
    public class Classification
    {
        public int Id { get; set; }
        public string Name { get; set; } = null!;
        public string? UserId { get; set; }

        public ICollection<Transaction> Transactions { get; set; } = new List<Transaction>();
        public ICollection<StatementIssuedSummaryItem> SummaryItems { get; set; } = new List<StatementIssuedSummaryItem>();
    }
}
