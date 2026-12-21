using System.Text.Json.Serialization;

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

        /// <summary>Gets a value indicating whether the matched transfer moves money between providers.</summary>
        public bool IsMatchedCrossBankTransfer { get; init; }

        /// <summary>Gets the shared identity of the matched transfer group, if any.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? TransferMatchId { get; init; }

        /// <summary>Gets when the current description override was applied.</summary>
        public DateTime? DescriptionOverrideChangedAtUtc { get; init; }

        /// <summary>Gets the customer-defined name assigned to this transaction.</summary>
        public string? NameOverride { get; init; }

        /// <summary>Gets when the current category override was applied.</summary>
        public DateTime? CategoryOverrideChangedAtUtc { get; init; }
    }
}
