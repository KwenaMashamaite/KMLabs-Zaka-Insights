namespace KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Entities
{
    /// <summary>Records an immutable change to a Discovery transaction override.</summary>
    public class DiscoveryTransactionOverrideHistory
    {
        /// <summary>Gets or sets the history entry identifier.</summary>
        public long Id { get; set; }

        /// <summary>Gets or sets the affected transaction identifier.</summary>
        public int TransactionId { get; set; }

        /// <summary>Gets or sets the affected transaction.</summary>
        public DiscoveryTransaction Transaction { get; set; } = null!;

        /// <summary>Gets or sets the overridden field.</summary>
        public string Field { get; set; } = null!;

        /// <summary>Gets or sets the previous override, or <see langword="null"/> for the imported value.</summary>
        public string? PreviousValue { get; set; }

        /// <summary>Gets or sets the new override, or <see langword="null"/> when reverted.</summary>
        public string? NewValue { get; set; }

        /// <summary>Gets or sets when the override changed.</summary>
        public DateTime ChangedAtUtc { get; set; }
    }
}
