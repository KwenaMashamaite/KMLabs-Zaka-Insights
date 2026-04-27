namespace KMLabs.ZakaInsights.DTOs.Banking.Capitec
{
    public sealed record CapitecBankTransactionFilter
    {
        public string? AccountType { get; init; }
        public string? AccountNumber { get; init; }
        public IReadOnlyCollection<string>? AccountNumbers { get; init; }
        public DateTime? FromDate { get; init; }
        public DateTime? ToDate { get; init; }
        public string? Description { get; init; }
        public string? Classification { get; init; }
        public decimal? MinimumMoneyIn { get; init; }
        public decimal? MaximumMoneyIn { get; init; }
        public decimal? MinimumMoneyOut { get; init; }
        public decimal? MaximumMoneyOut { get; init; }
        public decimal? MinimumFee { get; init; }
        public decimal? MaximumFee { get; init; }
        public decimal? MinimumBalance { get; init; }
        public decimal? MaximumBalance { get; init; }
        public CapitecBankTransactionSort Sort { get; init; } = new();
    }
}
