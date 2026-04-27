namespace KMLabs.ZakaInsights.DTOs.Banking.Discovery
{
    public sealed record DiscoveryBankTransactionFilter
    {
        public string? AccountType { get; init; }
        public string? AccountNumber { get; init; }
        public IReadOnlyCollection<string>? AccountNumbers { get; init; }
        public DateTime? FromDate { get; init; }
        public DateTime? ToDate { get; init; }
        public string? Type { get; init; }
        public string? CardNumberMasked { get; init; }
        public string? Details { get; init; }
        public decimal? MinimumAmount { get; init; }
        public decimal? MaximumAmount { get; init; }
        public bool? IsCredit { get; init; }
        public DiscoveryBankTransactionSort Sort { get; init; } = new();
    }
}
