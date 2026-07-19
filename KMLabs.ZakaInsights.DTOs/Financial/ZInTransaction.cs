namespace KMLabs.ZakaInsights.DTOs.Financial
{
    public sealed record ZInTransaction(
        string Provider,
        int Id,
        string AccountNumber,
        DateTime Date,
        string Description,
        string OriginalDescription,
        string? DescriptionOverride,
        string Category,
        string OriginalCategory,
        string? CategoryOverride,
        decimal? MoneyIn,
        decimal? MoneyOut,
        decimal? Fee,
        decimal? Balance,
        string? CardReference,
        string? ImportSource)
    {
        /// <summary>Gets the identifier of the authoritative imported transaction when this row is a split child.</summary>
        public int? ParentTransactionId { get; init; }

        /// <summary>Gets a value indicating whether this imported transaction currently has split children.</summary>
        public bool IsSplitParent { get; init; }

        /// <summary>Gets a value indicating whether this transaction participates in reporting and financial calculations.</summary>
        public bool IsReportable => !IsSplitParent;

        public bool IsMatchedInternalTransfer { get; init; }
    }
}
