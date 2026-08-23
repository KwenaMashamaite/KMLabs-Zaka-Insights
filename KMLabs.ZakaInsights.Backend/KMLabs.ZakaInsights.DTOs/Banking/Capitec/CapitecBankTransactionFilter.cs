using System.ComponentModel;

namespace KMLabs.ZakaInsights.DTOs.Banking.Capitec
{
    public sealed record CapitecBankTransactionFilter
    {
        /// <summary>Gets whether split parents should remain in the returned traceability list.</summary>
        public bool IncludeSplitParents { get; init; }

        [Description("Filter by account type name (e.g. 'Transaction', 'Savings').")]
        public string? AccountType { get; init; }

        [Description("Filter by a single account number.")]
        public string? AccountNumber { get; init; }

        [Description("Filter by multiple account numbers. Takes precedence over AccountNumber when provided.")]
        public IReadOnlyCollection<string>? AccountNumbers { get; init; }

        [Description("Include only transactions on or after this date (ISO 8601, e.g. '2024-01-01').")]
        public DateTime? FromDate { get; init; }

        [Description("Include only transactions on or before this date (ISO 8601, e.g. '2024-12-31').")]
        public DateTime? ToDate { get; init; }

        [Description("Filter by a keyword in the transaction description.")]
        public string? Description { get; init; }

        [Description("Filter by transaction classification category name.")]
        public string? Classification { get; init; }

        [Description("Include only transactions where money in is at least this amount (ZAR).")]
        public decimal? MinimumMoneyIn { get; init; }

        [Description("Include only transactions where money in is at most this amount (ZAR).")]
        public decimal? MaximumMoneyIn { get; init; }

        [Description("Include only transactions where money out is at least this amount (ZAR, positive value).")]
        public decimal? MinimumMoneyOut { get; init; }

        [Description("Include only transactions where money out is at most this amount (ZAR, positive value).")]
        public decimal? MaximumMoneyOut { get; init; }

        [Description("Include only transactions where the fee is at least this amount (ZAR, positive value).")]
        public decimal? MinimumFee { get; init; }

        [Description("Include only transactions where the fee is at most this amount (ZAR, positive value).")]
        public decimal? MaximumFee { get; init; }

        [Description("Include only transactions where the running balance is at least this amount (ZAR).")]
        public decimal? MinimumBalance { get; init; }

        [Description("Include only transactions where the running balance is at most this amount (ZAR).")]
        public decimal? MaximumBalance { get; init; }

        [Description("Sort options. Defaults to Date ascending.")]
        public CapitecBankTransactionSort Sort { get; init; } = new();
    }
}
