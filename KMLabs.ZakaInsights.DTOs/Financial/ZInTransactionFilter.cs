namespace KMLabs.ZakaInsights.DTOs.Financial
{
    public sealed record ZInTransactionFilter
    {
        public string? AccountType { get; init; }

        public IReadOnlyCollection<string>? AccountNumbers { get; init; }

        public DateTime? FromDate { get; init; }

        public DateTime? ToDate { get; init; }

        public string? Category { get; init; }

        public string? Description { get; init; }

        public string? CardReference { get; init; }

        public ZInTransactionFlow? Flow { get; init; }

        public decimal? MinimumAmount { get; init; }

        public decimal? MaximumAmount { get; init; }

        public decimal? MinimumMoneyIn { get; init; }

        public decimal? MaximumMoneyIn { get; init; }

        public decimal? MinimumMoneyOut { get; init; }

        public decimal? MaximumMoneyOut { get; init; }

        public decimal? MinimumFee { get; init; }

        public decimal? MaximumFee { get; init; }

        public decimal? MinimumBalance { get; init; }

        public decimal? MaximumBalance { get; init; }

        public ZInTransactionSort Sort { get; init; } = new(
            ZInTransactionSortBy.Date,
            Banking.Common.TransactionSortDirection.Descending);
    }
}
