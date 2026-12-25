using KMLabs.ZakaInsights.DTOs.Banking.Common;

namespace KMLabs.ZakaInsights.DTOs.Financial
{
    public sealed record ZInAccount(
        string Provider,
        string AccountNumber,
        string AccountType,
        ZInAccountKind Kind,
        string Name,
        decimal? CurrentBalance,
        decimal? OpeningBalance,
        decimal? AvailableBalance,
        DateTime? StatementFromDate,
        DateTime? StatementToDate,
        decimal? CreditLimit,
        decimal? MinimumAmountDue,
        decimal? FullPaymentDue,
        DateTime? PaymentDate,
        int? NoticePeriodDays,
        decimal? CreditInterestRatePercent,
        IReadOnlyList<DateTime> StatementMonths,
        IReadOnlyList<ZInStatementHistory> StatementHistory)
    {
        /// <summary>Internal evidence of imported statement date coverage.</summary>
        [System.Text.Json.Serialization.JsonIgnore]
        public IReadOnlyList<StatementCoverageRange> StatementCoverage { get; init; } = [];
    }
}
