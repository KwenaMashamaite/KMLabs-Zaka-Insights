using KMLabs.ZakaInsights.DTOs.Financial;

namespace KMLabs.ZakaInsights.Application.Interfaces
{
    /// <summary>Manages customer-defined rules that extend automatic transfer matching.</summary>
    public interface ITransferRuleService
    {
        /// <summary>Gets transfer rules owned by the signed-in user.</summary>
        /// <param name="ct">Stops the operation when cancellation is requested.</param>
        /// <returns>The user's transfer rules ordered by most recently updated.</returns>
        Task<IReadOnlyList<ZInTransferRule>> GetAsync(CancellationToken ct = default);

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
