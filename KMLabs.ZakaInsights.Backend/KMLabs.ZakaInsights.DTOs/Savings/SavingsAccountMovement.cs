namespace KMLabs.ZakaInsights.DTOs.Savings;

/// <summary>
/// Represents an imported transaction that changes a savings account balance.
/// </summary>
/// <param name="AccountNumber">The savings account number.</param>
/// <param name="AccountName">The customer-facing savings account name.</param>
/// <param name="Date">The date on which the movement was recorded.</param>
/// <param name="MoneyIn">The amount credited to the account, when applicable.</param>
/// <param name="MoneyOut">The amount debited from the account, when applicable.</param>
/// <param name="Fee">The fee charged as part of the movement, when applicable.</param>
/// <param name="Balance">The account balance recorded after the movement, when supplied by the provider.</param>
public sealed record SavingsAccountMovement(
    string AccountNumber,
    string AccountName,
    DateTime Date,
    decimal? MoneyIn,
    decimal? MoneyOut,
    decimal? Fee,
    decimal? Balance)
{
    /// <summary>
    /// Gets the signed effect of the movement on the account balance.
    /// </summary>
    public decimal NetAmount =>
        Math.Abs(MoneyIn ?? 0m) - Math.Abs(MoneyOut ?? 0m) - Math.Abs(Fee ?? 0m);
}
