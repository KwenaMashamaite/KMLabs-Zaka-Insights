using KMLabs.ZakaInsights.Domain.Financial;

namespace KMLabs.ZakaInsights.DTOs.Financial
{
    /// <summary>Describes a customer-defined transfer matching rule.</summary>
    /// <param name="Id">The rule identifier.</param>
    /// <param name="Name">The customer-facing rule name.</param>
    /// <param name="Type">Whether the rule is inter-account or cross-bank.</param>
    /// <param name="SourceProvider">The source provider key.</param>
    /// <param name="SourceAccountNumber">The source account number.</param>
    /// <param name="SourceDescription">The selected source description pattern.</param>
    /// <param name="SourceCategory">The selected source category.</param>
    /// <param name="DestinationProvider">The destination provider key.</param>
    /// <param name="DestinationAccountNumber">The destination account number.</param>
    /// <param name="DestinationDescription">The selected destination description pattern.</param>
    /// <param name="DestinationCategory">The selected destination category.</param>
    /// <param name="ApplyToExistingTransactions">Whether existing transactions are eligible.</param>
    /// <param name="ApplyToFutureTransactions">Whether future transactions are eligible.</param>
    /// <param name="CreatedAtUtc">When the rule was created.</param>
    /// <param name="UpdatedAtUtc">When the rule was last updated.</param>
    public sealed record ZInTransferRule(
        int Id,
        string Name,
        TransferRuleType Type,
        string SourceProvider,
        string SourceAccountNumber,
        string SourceDescription,
        string SourceCategory,
        string DestinationProvider,
        string DestinationAccountNumber,
        string DestinationDescription,
        string DestinationCategory,
        bool ApplyToExistingTransactions,
        bool ApplyToFutureTransactions,
        DateTime CreatedAtUtc,
        DateTime UpdatedAtUtc);
}
