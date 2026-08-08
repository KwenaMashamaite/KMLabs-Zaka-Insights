namespace KMLabs.ZakaInsights.DTOs.Banking.Discovery
{
    public sealed record DiscoveryBankTransaction(
        int Id,
        string AccountNumber,
        DateTime Date,
        string Type,
        string OriginalType,
        string? TypeOverride,
        string? CardNumberMasked,
        string Details,
        string OriginalDetails,
        string? DetailsOverride,
        string ImportSource,
        decimal Amount,
        bool IsCredit)
    {
        /// <summary>Gets the authoritative imported transaction identifier for a split child.</summary>
        public int? ParentTransactionId { get; init; }

        /// <summary>Gets a value indicating whether this imported transaction has split children.</summary>
        public bool IsSplitParent { get; init; }

        /// <summary>Gets when the current description override was applied.</summary>
        public DateTime? DescriptionOverrideChangedAtUtc { get; init; }

        /// <summary>Gets the customer-defined name assigned to this transaction.</summary>
        public string? NameOverride { get; init; }

        /// <summary>Gets when the current category override was applied.</summary>
        public DateTime? CategoryOverrideChangedAtUtc { get; init; }
    }
}
