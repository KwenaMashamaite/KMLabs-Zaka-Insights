using KMLabs.ZakaInsights.Domain.Financial;

namespace KMLabs.ZakaInsights.DataAccess.Transfers.Entities
{
    /// <summary>Represents a built-in transfer matching rule presented to customers.</summary>
    public sealed class SystemTransferRule
    {
        /// <summary>Gets or sets the database identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the stable application key.</summary>
        public string Key { get; set; } = string.Empty;

        /// <summary>Gets or sets the customer-facing rule name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the financial provider description.</summary>
        public string Provider { get; set; } = string.Empty;

        /// <summary>Gets or sets whether the rule matches inter-account or cross-bank transfers.</summary>
        public TransferRuleType Type { get; set; }

        /// <summary>Gets or sets the source transaction pattern.</summary>
        public string SourcePattern { get; set; } = string.Empty;

        /// <summary>Gets or sets the destination transaction pattern.</summary>
        public string DestinationPattern { get; set; } = string.Empty;

        /// <summary>Gets or sets the additional matching requirements.</summary>
        public string MatchRequirements { get; set; } = string.Empty;
    }
}
