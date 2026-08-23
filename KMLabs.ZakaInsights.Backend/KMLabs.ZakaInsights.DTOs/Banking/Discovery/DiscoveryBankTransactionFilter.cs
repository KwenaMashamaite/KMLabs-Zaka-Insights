using System.ComponentModel;

namespace KMLabs.ZakaInsights.DTOs.Banking.Discovery
{
    public sealed record DiscoveryBankTransactionFilter
    {
        /// <summary>Gets whether split parents should remain in the returned traceability list.</summary>
        public bool IncludeSplitParents { get; init; }

        [Description("Filter by account type (e.g. 'Cheque', 'Savings', 'CreditCard').")]
        public string? AccountType { get; init; }

        [Description("Filter by a single account number.")]
        public string? AccountNumber { get; init; }

        [Description("Filter by multiple account numbers. Takes precedence over AccountNumber when provided.")]
        public IReadOnlyCollection<string>? AccountNumbers { get; init; }

        [Description("Include only transactions on or after this date (ISO 8601, e.g. '2024-01-01').")]
        public DateTime? FromDate { get; init; }

        [Description("Include only transactions on or before this date (ISO 8601, e.g. '2024-12-31').")]
        public DateTime? ToDate { get; init; }

        [Description("Filter by transaction type (e.g. 'Purchase', 'Transfer', 'ATM').")]
        public string? Type { get; init; }

        [Description("Filter by masked card number (e.g. '****1234').")]
        public string? CardNumberMasked { get; init; }

        [Description("Filter by a keyword in the transaction details/description.")]
        public string? Details { get; init; }

        [Description("Include only transactions with an amount of at least this value (ZAR).")]
        public decimal? MinimumAmount { get; init; }

        [Description("Include only transactions with an amount of at most this value (ZAR).")]
        public decimal? MaximumAmount { get; init; }

        [Description("Filter by credit/debit direction. True = money in (credit), False = money out (debit).")]
        public bool? IsCredit { get; init; }

        [Description("Sort options. Defaults to Date ascending.")]
        public DiscoveryBankTransactionSort Sort { get; init; } = new();
    }
}
