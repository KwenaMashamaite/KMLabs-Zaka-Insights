using KMLabs.ZakaInsights.DTOs.Financial;

namespace KMLabs.ZakaInsights.Application.Interfaces
{
    /// <summary>Manages customer-defined rules that extend automatic transfer matching.</summary>
    public interface ITransferRuleService
    {
        /// <summary>Runs a server-owned final validation and write with the same scoped transaction.</summary>
        /// <typeparam name="T">The type of the write outcome.</typeparam>
        /// <param name="write">The server-owned validation and mutation callback.</param>
        /// <param name="isApplied">Determines whether the operation committed a business change.</param>
        /// <param name="ct">Cancels the operation and rolls back any uncommitted changes.</param>
        /// <returns>The outcome after the service commits or rolls back.</returns>
        Task<T> InWriteTransactionAsync<T>(Func<CancellationToken, Task<T>> write, Func<T, bool> isApplied, CancellationToken ct);

        /// <summary>Gets transfer rules owned by the signed-in user.</summary>
        /// <param name="ct">Stops the operation when cancellation is requested.</param>
        /// <returns>The user's transfer rules ordered by most recently updated.</returns>
        Task<IReadOnlyList<ZInTransferRule>> GetAsync(CancellationToken ct = default);

        /// <summary>Gets persisted system transfer rules with the signed-in user's enabled state.</summary>
        /// <param name="internalTransferMatchingEnabled">Whether inter-account system matching is enabled.</param>
        /// <param name="crossBankTransferMatchingEnabled">Whether cross-bank system matching is enabled.</param>
        /// <param name="ct">Stops the operation when cancellation is requested.</param>
        /// <returns>The system transfer rules ordered by identifier.</returns>
        Task<IReadOnlyList<ZInSystemTransferRule>> GetSystemAsync(
            bool internalTransferMatchingEnabled,
            bool crossBankTransferMatchingEnabled,
            CancellationToken ct = default);

        /// <summary>Creates a rule from the selected source and destination transactions.</summary>
        /// <param name="request">The selected accounts, transactions, type, and application scope.</param>
        /// <param name="ct">Stops the operation when cancellation is requested.</param>
        /// <returns>The created transfer rule.</returns>
        Task<ZInTransferRule> CreateAsync(
            SaveZInTransferRuleRequest request,
            CancellationToken ct = default);

        /// <summary>Updates a customer-owned rule from newly selected transactions.</summary>
        /// <param name="ruleId">The rule identifier.</param>
        /// <param name="request">The replacement rule definition.</param>
        /// <param name="ct">Stops the operation when cancellation is requested.</param>
        /// <returns>The updated transfer rule.</returns>
        Task<ZInTransferRule> UpdateAsync(
            int ruleId,
            SaveZInTransferRuleRequest request,
            CancellationToken ct = default);

        /// <summary>Deletes a customer-owned transfer rule.</summary>
        /// <param name="ruleId">The rule identifier.</param>
        /// <param name="ct">Stops the operation when cancellation is requested.</param>
        Task DeleteAsync(int ruleId, CancellationToken ct = default);
    }
}
