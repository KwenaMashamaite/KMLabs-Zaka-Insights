using KMLabs.ZakaInsights.DataAccess.Security;

namespace KMLabs.ZakaInsights.DataAccess.Loans.CreditCards.Entities
{
    /// <summary>
    /// Stores the latest computed position for one credit-card account.
    /// </summary>
    public sealed class CreditCardAccount
    {
        /// <summary>Gets or sets the database identifier.</summary>
        public int Id { get; set; }
        /// <summary>Gets or sets the owning user identifier.</summary>
        public string UserId { get; set; } = null!;
        /// <summary>Gets or sets the normalized financial-provider key.</summary>
        public string Provider { get; set; } = null!;
        /// <summary>Gets or sets the provider account number.</summary>
        public string AccountNumber { get; set; } = null!;
        /// <summary>Gets or sets the customer-facing account name.</summary>
        public string AccountName { get; set; } = null!;
        /// <summary>Gets or sets the computed credit limit.</summary>
        [Encrypted]
        public decimal CreditLimit { get; set; }
        /// <summary>Gets or sets the computed amount owed.</summary>
        [Encrypted]
        public decimal AmountOwed { get; set; }
        /// <summary>Gets or sets the computed available credit.</summary>
        [Encrypted]
        public decimal AvailableCredit { get; set; }
        /// <summary>Gets or sets the computed utilization percentage.</summary>
        [Encrypted]
        public decimal UtilizationPercent { get; set; }
        /// <summary>Gets or sets the final date covered by the source statement.</summary>
        public DateTime DataThrough { get; set; }
        /// <summary>Gets or sets the time at which this projection was last computed.</summary>
        public DateTime UpdatedAtUtc { get; set; }
    }
}
