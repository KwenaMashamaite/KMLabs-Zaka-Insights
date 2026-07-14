namespace KMLabs.ZakaInsights.DocumentsImporter.Statements.Banks.Discovery.Models.Pdf.Models
{
    public class Transaction
    {
        public DateTime Date { get; set; }
        public string Type { get; set; } = string.Empty;
        public string? CardNumberMasked { get; set; }
        public string Details { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public bool IsCredit { get; set; }
    }
}
