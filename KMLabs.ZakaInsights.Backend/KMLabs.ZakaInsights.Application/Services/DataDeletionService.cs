using System.Transactions;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.DataAccess.Auth.Context;
using KMLabs.ZakaInsights.DataAccess.Chat.Context;
using KMLabs.ZakaInsights.DataAccess.Settings.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace KMLabs.ZakaInsights.Application.Services
{
    /// <inheritdoc />
    public sealed class DataDeletionService : IDataDeletionService
    {
        private readonly ICapitecBankService _capitecBankService;
        private readonly IDiscoveryBankService _discoveryBankService;
        private readonly ISavingsService _savingsService;
        private readonly ILoanService _loanService;
        private readonly IBudgetService _budgetService;
        private readonly ITransactionCategorizationService _transactionCategorizationService;
        private readonly AuthDbContext _authDb;
        private readonly SettingsDbContext _settingsDb;
        private readonly ChatDbContext _chatDb;
        private readonly ILogger<DataDeletionService> _logger;

        /// <summary>
        /// Creates a new data deletion service.
        /// </summary>
        /// <param name="capitecBankService">The Capitec Bank data service.</param>
        /// <param name="discoveryBankService">The Discovery Bank data service.</param>
        /// <param name="savingsService">The savings data service.</param>
        /// <param name="loanService">The loan and credit data service.</param>
        /// <param name="budgetService">The budget data service.</param>
        /// <param name="transactionCategorizationService">The transaction categorization data service.</param>
        /// <param name="authDb">The authentication data context.</param>
        /// <param name="settingsDb">The settings data context.</param>
        /// <param name="chatDb">The context containing account-owned assistant permission rows.</param>
        /// <param name="logger">The logger used for deletion diagnostics.</param>
        public DataDeletionService(
            ICapitecBankService capitecBankService,
            IDiscoveryBankService discoveryBankService,
            ISavingsService savingsService,
            ILoanService loanService,
            IBudgetService budgetService,
            ITransactionCategorizationService transactionCategorizationService,
            AuthDbContext authDb,
            SettingsDbContext settingsDb,
            ChatDbContext chatDb,
            ILogger<DataDeletionService> logger)
        {
            _capitecBankService = capitecBankService;
            _discoveryBankService = discoveryBankService;
            _savingsService = savingsService;
            _loanService = loanService;
            _budgetService = budgetService;
            _transactionCategorizationService = transactionCategorizationService;
            _authDb = authDb;
            _settingsDb = settingsDb;
            _chatDb = chatDb;
            _logger = logger;
        }

        /// <inheritdoc />
        public async Task DeleteUserDataAsync(string userId, CancellationToken ct = default)
        {
            await ExecuteInTransactionAsync(async () =>
            {
                await _capitecBankService.DeleteUserDataAsync(userId, ct);
                await _discoveryBankService.DeleteUserDataAsync(userId, ct);
                await _savingsService.DeleteUserDataAsync(userId, ct);
                await _loanService.DeleteUserDataAsync(userId, ct);
                await _budgetService.DeleteUserDataAsync(userId, ct);
                await _transactionCategorizationService.DeleteUserDataAsync(userId, ct);
                await _chatDb.AgentToolOperationPermissions.Where(row => row.OwnerUserId == userId).ExecuteDeleteAsync(ct);
                await _chatDb.AgentToolPermissions.Where(row => row.OwnerUserId == userId).ExecuteDeleteAsync(ct);
                await DeleteSettingsDataAsync(userId, ct);
                await DeleteAuthenticationDataAsync(userId, ct);
            });

            _logger.LogInformation("Deleted all account-owned data for {UserId}.", userId);
        }

        private static async Task ExecuteInTransactionAsync(Func<Task> deleteOperation)
        {
            using var scope = new TransactionScope(
                TransactionScopeOption.Required,
                new TransactionOptions { IsolationLevel = IsolationLevel.ReadCommitted },
                TransactionScopeAsyncFlowOption.Enabled);

            await deleteOperation();

            scope.Complete();
        }

        private async Task DeleteAuthenticationDataAsync(string userId, CancellationToken ct)
        {
            await _authDb.AccessTokens
                .Where(token => token.UserId == userId)
                .ExecuteDeleteAsync(ct);

            await _authDb.Users
                .Where(user => user.Id == userId)
                .ExecuteDeleteAsync(ct);
        }

        private async Task DeleteSettingsDataAsync(string userId, CancellationToken ct)
        {
            await _settingsDb.UserSettings
                .Where(settings => settings.UserId == userId)
                .ExecuteDeleteAsync(ct);
        }
    }
}
