using KMLabs.ZakaInsights.Domain.Financial;

namespace KMLabs.ZakaInsights.DTOs.Financial
{
    /// <summary>Contains the selected accounts and example transactions used to define a transfer rule.</summary>
    /// <param name="Name">The customer-facing rule name.</param>
    /// <param name="Type">Whether the rule links accounts at one provider or across providers.</param>
    /// <param name="SourceProvider">The source account provider key.</param>
    /// <param name="SourceAccountNumber">The source account number.</param>
    /// <param name="SourceTransactionId">The selected money-out transaction identifier.</param>
    /// <param name="DestinationProvider">The destination account provider key.</param>
    /// <param name="DestinationAccountNumber">The destination account number.</param>
    /// <param name="DestinationTransactionId">The selected money-in transaction identifier.</param>
    /// <param name="ApplyToExistingTransactions">Whether existing matching transactions are eligible.</param>
    /// <param name="ApplyToFutureTransactions">Whether future matching transactions are eligible.</param>
    public sealed record SaveZInTransferRuleRequest(
        string Name,
        TransferRuleType Type,
        string SourceProvider,
        string SourceAccountNumber,
        int SourceTransactionId,
        string DestinationProvider,
        string DestinationAccountNumber,
        int DestinationTransactionId,
        bool ApplyToExistingTransactions,
        bool ApplyToFutureTransactions);
}
