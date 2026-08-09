namespace KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Entities
{
    /// <summary>Stores a customer-defined name assignment for Discovery transactions.</summary>
    public class DiscoveryTransactionNameRule
    {
        /// <summary>Gets or sets the provider rule identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the owning user identifier.</summary>
        public string UserId { get; set; } = null!;

        /// <summary>Gets or sets the single transaction identifier when the rule is transaction-scoped.</summary>
        public int? TransactionId { get; set; }

        /// <summary>Gets or sets the original imported description used for matching.</summary>
        public string Description { get; set; } = null!;

        /// <summary>Gets or sets the customer-facing name.</summary>
        public string Name { get; set; } = null!;

        /// <summary>Gets or sets whether future matching transactions receive the name.</summary>
        public bool ApplyToFutureTransactions { get; set; }

        /// <summary>Gets or sets when the rule was created.</summary>
        public DateTime CreatedAtUtc { get; set; }
    }
}
