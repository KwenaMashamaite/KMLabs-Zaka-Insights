namespace KMLabs.ZakaInsights.DTOs.Financial
{
    public sealed record ZInAccount(
        string Provider,
        string AccountNumber,
        string AccountType,
        ZInAccountKind Kind,
        string Name,
        bool IsSavingsAccount,
        string? SavingsName,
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
        IReadOnlyList<ZInStatementHistory> StatementHistory);
}
