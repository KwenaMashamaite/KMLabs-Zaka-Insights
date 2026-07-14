namespace KMLabs.ZakaInsights.DocumentsImporter.Statements.Banks.Capitec.Models.Pdf
{
    public class Transaction
    {
        public DateTime Date { get; set; }
        public string Description { get; set; } = null!;
        public string Classification { get; set; } = null!;

        public decimal? MoneyIn { get; set; }
        public decimal? MoneyOut { get; set; }
        public decimal? Fee { get; set; }

        public decimal Balance { get; set; }
    }
}
