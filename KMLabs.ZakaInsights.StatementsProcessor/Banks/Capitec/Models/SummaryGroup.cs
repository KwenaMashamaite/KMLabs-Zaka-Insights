namespace KMLabs.ZakaInsights.StatementsImporter.Banks.Capitec.Models
{
    public class SummaryGroup
    {
        public string GroupName { get; set; } = null!;
        public decimal Total { get; set; }

        public List<SummaryItem> Items { get; set; } = new();
    }
}
