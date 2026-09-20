using KMLabs.ZakaInsights.DTOs.Loans.CreditCards;

namespace KMLabs.ZakaInsights.Application.Interfaces
{
    /// <summary>
    /// Provides loan and credit information derived from imported financial statements.
    /// </summary>
    public interface ILoanService
    {
        /// <summary>
        /// Gets the latest credit-card positions for the current user.
        /// </summary>
        /// <param name="ct">A token used to cancel the query.</param>
        /// <returns>The combined credit-card overview and its provider accounts.</returns>
        Task<ZInCreditCardOverview> GetCreditCardOverviewAsync(CancellationToken ct = default);

        /// <summary>
        /// Deletes every computed loan and credit position owned by the specified user.
        /// </summary>
        /// <param name="userId">The user whose credit-card information must be deleted.</param>
        /// <param name="ct">A token used to cancel the operation.</param>
        Task DeleteUserDataAsync(string userId, CancellationToken ct = default);
    }
}
