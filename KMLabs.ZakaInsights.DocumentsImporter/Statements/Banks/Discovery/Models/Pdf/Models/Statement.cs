namespace KMLabs.ZakaInsights.DocumentsImporter.Statements.Banks.Discovery.Models.Pdf.Models
{
    public class Statement
    {
        public string AccountNumber { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;

        public DateTime StatementDate { get; set; }
        public DateTime PeriodFrom { get; set; }
        public DateTime PeriodTo { get; set; }

        public decimal OpeningBalance { get; set; }
        public decimal ClosingBalance { get; set; }

        public bool IsCredit { get; set; }
        public bool IsSavingsAccount { get; set; }

        public int? NoticePeriodDays { get; set; }
        public decimal? CreditInterestRatePercent { get; set; }

        public decimal CreditLimit { get; set; }
        public decimal MinimumDue { get; set; }
        public decimal FullPaymentDue { get; set; }
        public DateTime PaymentDate { get; set; }

        public List<Transaction> Transactions { get; set; } = new();
    }
}
