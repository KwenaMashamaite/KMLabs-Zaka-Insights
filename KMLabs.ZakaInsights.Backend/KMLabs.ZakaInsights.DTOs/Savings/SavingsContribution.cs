namespace KMLabs.ZakaInsights.DTOs.Savings
{
    /// <summary>
    /// Represents money contributed to a savings account through an imported credit transaction.
    /// </summary>
    /// <param name="AccountNumber">The savings account number.</param>
    /// <param name="AccountName">The customer-facing savings account name.</param>
    /// <param name="Date">The date on which the contribution was recorded.</param>
    /// <param name="Amount">The positive contribution amount.</param>
    public sealed record SavingsContribution(
        string AccountNumber,
        string AccountName,
        DateTime Date,
        decimal Amount);
}
