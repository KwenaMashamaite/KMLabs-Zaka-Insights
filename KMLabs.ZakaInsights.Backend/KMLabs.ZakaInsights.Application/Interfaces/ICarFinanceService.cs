using KMLabs.ZakaInsights.DTOs.Loans.CarFinance;

namespace KMLabs.ZakaInsights.Application.Interfaces;

/// <summary>Provides owner-scoped car finance agreements, statement history and statement transactions.</summary>
public interface ICarFinanceService
{
    /// <summary>Retrieves the authenticated user's finance agreements with the latest imported statement for each.</summary>
    /// <param name="ct">A token used to cancel the operation.</param>
    /// <returns>The agreements and their latest reported positions, with masked account references.</returns>
    Task<IReadOnlyList<ZInCarFinanceAccount>> GetAccountsAsync(CancellationToken ct = default);

    /// <summary>Retrieves the statement history for an agreement owned by the authenticated user.</summary>
    /// <param name="accountId">The internal identifier of the finance agreement.</param>
    /// <param name="ct">A token used to cancel the operation.</param>
    /// <returns>The imported statement snapshots, ordered by period end and statement date, newest first.</returns>
    /// <exception cref="KeyNotFoundException">The agreement does not exist or is not owned by the authenticated user.</exception>
    Task<IReadOnlyList<ZInCarFinanceStatement>> GetStatementsAsync(int accountId, CancellationToken ct = default);

    /// <summary>Retrieves the provider-reported activity for a statement owned by the authenticated user.</summary>
    /// <param name="statementId">The internal identifier of the imported statement.</param>
    /// <param name="ct">A token used to cancel the operation.</param>
    /// <returns>The statement transactions in their original reported sequence.</returns>
    /// <exception cref="KeyNotFoundException">The statement does not exist or is not owned by the authenticated user.</exception>
    Task<IReadOnlyList<ZInCarFinanceTransaction>> GetTransactionsAsync(int statementId, CancellationToken ct = default);

    /// <summary>Deletes the specified user's structured car finance agreements, statements and transactions.</summary>
    /// <param name="userId">The identifier of the user whose finance data is being removed.</param>
    /// <param name="ct">A token used to cancel the operation.</param>
    /// <returns>A task representing completion of the deletion.</returns>
    /// <remarks>This operation belongs to the user-data deletion workflow; related finance rows are removed through cascading relationships.</remarks>
    /// <exception cref="ArgumentException">The user identifier is missing.</exception>
    Task DeleteUserDataAsync(string userId, CancellationToken ct = default);
}
