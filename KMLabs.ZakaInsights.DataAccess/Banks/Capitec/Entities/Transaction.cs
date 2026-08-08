namespace KMLabs.ZakaInsights.DataAccess.Banks.Capitec.Entities
{
    using KMLabs.ZakaInsights.DataAccess.Security;

    public class Transaction
    {
        public int Id { get; set; }

        public int StatementId { get; set; }
        public Statement Statement { get; set; } = null!;

        /// <summary>Gets or sets the authoritative imported transaction identifier for a split child.</summary>
        public int? ParentTransactionId { get; set; }

        /// <summary>Gets or sets the authoritative imported transaction for a split child.</summary>
        public Transaction? ParentTransaction { get; set; }

        /// <summary>Gets the independently managed child transactions created from this imported transaction.</summary>
        public ICollection<Transaction> SplitTransactions { get; set; } = [];

        public DateTime Date { get; set; }
        public string Description { get; set; } = null!;
        public string? DescriptionOverride { get; set; }

        /// <summary>Gets or sets the customer-defined name assigned to this transaction.</summary>
        public string? NameOverride { get; set; }

        /// <summary>Gets or sets when the current description override was applied.</summary>
        public DateTime? DescriptionOverrideChangedAtUtc { get; set; }

        public int ClassificationId { get; set; }
        public Classification Classification { get; set; } = null!;
        public string? CategoryOverride { get; set; }

        /// <summary>Gets or sets when the current category override was applied.</summary>
        public DateTime? CategoryOverrideChangedAtUtc { get; set; }

        /// <summary>Gets the immutable override changes recorded for this transaction.</summary>
        public ICollection<TransactionOverrideHistory> OverrideHistory { get; set; } = [];

        [Encrypted]
        public decimal? MoneyIn { get; set; }
        [Encrypted]
        public decimal? MoneyOut { get; set; }
        [Encrypted]
        public decimal? Fee { get; set; }

        [Encrypted]
        public decimal Balance { get; set; }
    }
}
