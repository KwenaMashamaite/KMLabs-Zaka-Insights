using KMLabs.ZakaInsights.DTOs.Loans.CarFinance;

namespace KMLabs.ZakaInsights.Application.Interfaces;

public interface ICarFinanceService
{
    Task<IReadOnlyList<ZInCarFinanceAccount>> GetAccountsAsync(CancellationToken ct = default);
    Task<IReadOnlyList<ZInCarFinanceStatement>> GetStatementsAsync(int accountId, CancellationToken ct = default);
    Task<IReadOnlyList<ZInCarFinanceTransaction>> GetTransactionsAsync(int statementId, CancellationToken ct = default);
    Task DeleteUserDataAsync(string userId, CancellationToken ct = default);
}
