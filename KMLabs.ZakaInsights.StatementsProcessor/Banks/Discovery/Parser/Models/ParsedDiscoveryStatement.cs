using System;
using System.Collections.Generic;
using System.Text;

namespace KMLabs.ZakaInsights.StatementsImporter.Banks.Discovery.Parser.Models
{
    public class ParsedDiscoveryStatement
    {
        public string AccountNumber { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;

        public DateTime StatementDate { get; set; }
        public DateTime PeriodFrom { get; set; }
        public DateTime PeriodTo { get; set; }

        public decimal OpeningBalance { get; set; }
        public decimal ClosingBalance { get; set; }

        public bool IsCredit { get; set; }

        public decimal CreditLimit { get; set; }
        public decimal MinimumDue { get; set; }
        public decimal FullPaymentDue { get; set; }
        public DateTime PaymentDate { get; set; }

        public List<ParsedTransaction> Transactions { get; set; } = new();
    }

    public class ParsedTransaction
    {
        public DateTime Date { get; set; }
        public string Type { get; set; } = string.Empty;
        public string? CardNumberMasked { get; set; }
        public string Details { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public bool IsCredit { get; set; }
    }
}
