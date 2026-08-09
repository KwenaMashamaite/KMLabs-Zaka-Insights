using KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Enums;

namespace KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Entities
{
    using KMLabs.ZakaInsights.DataAccess.Security;

    public class DiscoveryTransaction
    {
        public int Id { get; set; }

        public int StatementId { get; set; }
        public DiscoveryStatementBase Statement { get; set; } = null!;

        /// <summary>Gets or sets the authoritative imported transaction identifier for a split child.</summary>
        public int? ParentTransactionId { get; set; }

        /// <summary>Gets or sets the authoritative imported transaction for a split child.</summary>
        public DiscoveryTransaction? ParentTransaction { get; set; }

        /// <summary>Gets the independently managed child transactions created from this imported transaction.</summary>
        public ICollection<DiscoveryTransaction> SplitTransactions { get; set; } = [];

        public DateTime Date { get; set; }

        public string? CardNumberMasked { get; set; }

        public int? TransactionTypeId { get; set; }
        public DiscoveryTransactionType? TransactionType { get; set; }

        public string Type { get; set; } = string.Empty;
        public string? TypeOverride { get; set; }

        /// <summary>Gets or sets when the current category override was applied.</summary>
        public DateTime? CategoryOverrideChangedAtUtc { get; set; }

        public string Details { get; set; } = string.Empty;
        public string? DetailsOverride { get; set; }

        /// <summary>Gets or sets the customer-defined name assigned to this transaction.</summary>
        public string? NameOverride { get; set; }

        /// <summary>Gets or sets when the current description override was applied.</summary>
        public DateTime? DescriptionOverrideChangedAtUtc { get; set; }

        /// <summary>Gets the immutable override changes recorded for this transaction.</summary>
        public ICollection<DiscoveryTransactionOverrideHistory> OverrideHistory { get; set; } = [];

        public DiscoveryTransactionImportSource ImportSource { get; set; }
            = DiscoveryTransactionImportSource.statementFile;

        [Encrypted]
        public decimal Amount { get; set; }
        public bool IsCredit { get; set; }
    }
}
