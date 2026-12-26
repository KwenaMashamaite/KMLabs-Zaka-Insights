namespace KMLabs.ZakaInsights.DTOs.Banking.Common
{
    public sealed record BankAccountInfo(
        string AccountNumber,
        string AccountType,
        string Name,
        decimal? CurrentBalance = null,
        decimal? OpeningBalance = null,
        decimal? AvailableBalance = null,
        DateTime? StatementFromDate = null,
        DateTime? StatementToDate = null,
        decimal? CreditLimit = null,
        decimal? MinimumAmountDue = null,
        decimal? FullPaymentDue = null,
        DateTime? PaymentDate = null,
        int? NoticePeriodDays = null,
        decimal? CreditInterestRatePercent = null,
        IReadOnlyList<DateTime>? StatementMonths = null,
        IReadOnlyList<StatementHistoryItem>? StatementHistory = null)
    {
        /// <summary>Internal evidence of imported statement date coverage.</summary>
        [System.Text.Json.Serialization.JsonIgnore]
        public IReadOnlyList<StatementCoverageRange> StatementCoverage { get; init; } = [];
    }

    public sealed record StatementHistoryItem(
        DateTime Month,
        DateTime UploadedAtUtc,
        int? DocumentId = null);
}
