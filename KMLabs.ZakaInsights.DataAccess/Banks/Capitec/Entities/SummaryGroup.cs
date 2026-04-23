namespace KMLabs.ZakaInsights.DataAccess.Banks.Capitec.Entities
{
    public class SummaryGroup
    {
        public int Id { get; set; }
        public string Name { get; set; } = null!;

        public ICollection<StatementIssuedSummary> Summaries { get; set; } = new List<StatementIssuedSummary>();
    }
}
