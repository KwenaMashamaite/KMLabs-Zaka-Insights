using System;
using System.Collections.Generic;
using System.Text;

namespace KMLabs.ZakaInsights.StatementsImporter.Core.Models
{
    public class PdfWord
    {
        public string Text { get; set; } = null!;
        public int PageNumber { get; set; }
        public double PageHeight { get; set; }
        public double X { get; set; }
        public double Right { get; set; }
        public double Y { get; set; }
    }

    public class ColumnRange
    {
        public double Anchor { get; set; }
        public double Start { get; set; }
        public double End { get; set; }
    }

    public class StatementData
    {
        public string AccountNumber { get; set; } = null!;
        public string AccountType { get; set; } = null!;

        public DateTime FromDate { get; set; }
        public DateTime ToDate { get; set; }
        public DateTime PrintDate { get; set; }

        public decimal OpeningBalance { get; set; }
        public decimal ClosingBalance { get; set; }
        public decimal AvailableBalance { get; set; }

        public List<TransactionData> Transactions { get; set; } = new();
        public List<SummaryGroupData> Summaries { get; set; } = new();
    }

    public class TransactionData
    {
        public DateTime Date { get; set; }
        public string Description { get; set; } = null!;
        public string Classification { get; set; } = null!;

        public decimal? MoneyIn { get; set; }
        public decimal? MoneyOut { get; set; }
        public decimal? Fee { get; set; }

        public decimal Balance { get; set; }
    }

    public class SummaryGroupData
    {
        public string GroupName { get; set; } = null!;
        public decimal Total { get; set; }

        public List<SummaryItemData> Items { get; set; } = new();
    }

    public class SummaryItemData
    {
        public string Classification { get; set; } = null!;
        public decimal Amount { get; set; }
    }
}
