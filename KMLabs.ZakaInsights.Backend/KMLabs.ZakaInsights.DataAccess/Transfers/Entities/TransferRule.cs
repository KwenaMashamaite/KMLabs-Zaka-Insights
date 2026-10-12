using KMLabs.ZakaInsights.DataAccess.Security;
using KMLabs.ZakaInsights.Domain.Financial;

namespace KMLabs.ZakaInsights.DataAccess.Transfers.Entities
{
    /// <summary>Stores a customer-defined transfer matching rule.</summary>
    public sealed class TransferRule
    {
        /// <summary>Gets or sets the rule identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the owning user identifier.</summary>
        public string UserId { get; set; } = null!;

        /// <summary>Gets or sets the customer-facing rule name.</summary>
        [Encrypted]
        public string Name { get; set; } = null!;

        /// <summary>Gets or sets whether the rule is inter-account or cross-bank.</summary>
        public TransferRuleType Type { get; set; }

        /// <summary>Gets or sets the source provider key.</summary>
        public string SourceProvider { get; set; } = null!;

        /// <summary>Gets or sets the source account number.</summary>
        [Encrypted]
        public string SourceAccountNumber { get; set; } = null!;

        /// <summary>Gets or sets the source transaction description pattern.</summary>
        [Encrypted]
        public string SourceDescription { get; set; } = null!;

        /// <summary>Gets or sets the source transaction category.</summary>
        [Encrypted]
        public string SourceCategory { get; set; } = null!;

        /// <summary>Gets or sets the destination provider key.</summary>
        public string DestinationProvider { get; set; } = null!;

        /// <summary>Gets or sets the destination account number.</summary>
        [Encrypted]
        public string DestinationAccountNumber { get; set; } = null!;

        /// <summary>Gets or sets the destination transaction description pattern.</summary>
        [Encrypted]
        public string DestinationDescription { get; set; } = null!;

        /// <summary>Gets or sets the destination transaction category.</summary>
        [Encrypted]
        public string DestinationCategory { get; set; } = null!;

        /// <summary>Gets or sets whether transactions imported before rule creation are eligible.</summary>
        public bool ApplyToExistingTransactions { get; set; }

        /// <summary>Gets or sets whether transactions imported after rule creation are eligible.</summary>
        public bool ApplyToFutureTransactions { get; set; }

        /// <summary>Gets or sets when the rule was created.</summary>
        public DateTime CreatedAtUtc { get; set; }

        /// <summary>Gets or sets when the rule was last updated.</summary>
        public DateTime UpdatedAtUtc { get; set; }
    }
}
