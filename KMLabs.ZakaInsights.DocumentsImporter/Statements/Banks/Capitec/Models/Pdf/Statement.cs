namespace KMLabs.ZakaInsights.DocumentsImporter.Statements.Banks.Capitec.Models.Pdf
{
    public class Statement
    {
        public string AccountNumber { get; set; } = null!;
        public string AccountName { get; set; } = null!;
        public string AccountType { get; set; } = null!;

        public DateTime FromDate { get; set; }
        public DateTime ToDate { get; set; }
        public DateTime PrintDate { get; set; }

        public decimal OpeningBalance { get; set; }
        public decimal ClosingBalance { get; set; }
        public decimal AvailableBalance { get; set; }

        public List<Transaction> Transactions { get; set; } = new();
        public List<SummaryGroup> Summaries { get; set; } = new();
    }
}
