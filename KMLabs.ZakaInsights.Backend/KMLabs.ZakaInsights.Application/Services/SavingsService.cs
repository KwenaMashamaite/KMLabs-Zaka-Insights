using System.Transactions;
using AutoMapper;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Mapping;
using KMLabs.ZakaInsights.Application.Providers;
using KMLabs.ZakaInsights.Application.Security;
using KMLabs.ZakaInsights.DataAccess.Savings.Context;
using KMLabs.ZakaInsights.DTOs.Banking.Common;
using KMLabs.ZakaInsights.DTOs.Financial;
using KMLabs.ZakaInsights.DTOs.Savings;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SavingsAllocationCommitEntity = KMLabs.ZakaInsights.DataAccess.Savings.Entities.SavingsAllocationCommit;
using SavingsAllocationEntity = KMLabs.ZakaInsights.DataAccess.Savings.Entities.SavingsAllocation;
using SavingsGoalEntity = KMLabs.ZakaInsights.DataAccess.Savings.Entities.SavingsGoal;
using SavingsTargetEntity = KMLabs.ZakaInsights.DataAccess.Savings.Entities.SavingsTarget;

namespace KMLabs.ZakaInsights.Application.Services
{
    /// <inheritdoc />
    internal sealed class SavingsService : ISavingsService
    {
        /// <inheritdoc />
        public Task<T> InWriteTransactionAsync<T>(Func<CancellationToken, Task<T>> write, Func<T, bool> isApplied, CancellationToken ct) =>
            KMLabs.ZakaInsights.Application.Services.ApplicationWriteTransaction.RunAsync(_savingsDb, write, isApplied, ct);

        private const string GoalMet = "Met";
        private const string GoalFailed = "Failed";
        private const string GoalInProgress = "In progress";

        private readonly SavingsDbContext _savingsDb;
        private readonly IReadOnlyDictionary<string, IFinancialProviderAdapter> _providers;
        private readonly ICurrentUserContext _currentUser;
        private readonly ILogger<SavingsService> _logger;
        private readonly IMapper _mapper;
        private readonly TimeProvider _timeProvider;

        /// <summary>
        /// Creates a new savings service.
        /// </summary>
        /// <param name="savingsDb">The savings data context.</param>
        /// <param name="providers">The registered financial provider adapters used to read savings accounts and contributions.</param>
        /// <param name="currentUser">The signed-in user context.</param>
        /// <param name="logger">The logger used for savings diagnostics.</param>
        /// <param name="mapper">The object mapper.</param>
        /// <param name="timeProvider">The clock used for savings dates, or the system clock by default.</param>
        public SavingsService(
            SavingsDbContext savingsDb,
            IEnumerable<IFinancialProviderAdapter> providers,
            ICurrentUserContext currentUser,
            ILogger<SavingsService> logger,
            IMapper mapper,
            TimeProvider? timeProvider = null)
        {
            _savingsDb = savingsDb;
            _providers = providers.ToDictionary(
                provider => provider.Provider.Key,
                StringComparer.OrdinalIgnoreCase);
            _currentUser = currentUser;
            _logger = logger;
            _mapper = mapper;
            _timeProvider = timeProvider ?? TimeProvider.System;
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<SavingsAccountInfo>> GetSavingsAccountsAsync(CancellationToken ct = default)
        {
            _logger.LogDebug("Getting savings accounts.");

            var accounts = await GetSavingsAccountRecordsAsync(ct);

            return accounts
                .Select(account => new SavingsAccountInfo(
                    _providers[account.Provider].Provider.DisplayName,
                    account.AccountNumber,
                    account.AccountType,
                    account.Name,
                    account.Name,
                    account.CurrentBalance ?? 0m))
                .OrderBy(account => account.Provider)
                .ThenBy(account => account.DisplayName)
                .ThenBy(account => account.AccountNumber)
                .ToList();
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<SavingsContribution>> GetContributionsAsync(CancellationToken ct = default)
        {
            var savingsAccounts = await GetSavingsAccountRecordsAsync(ct);
            if (savingsAccounts.Count == 0)
            {
                return [];
            }

            var contributions = new List<SavingsContribution>();
            foreach (var providerAccounts in savingsAccounts.GroupBy(account => account.Provider, StringComparer.OrdinalIgnoreCase))
            {
                if (!_providers.TryGetValue(providerAccounts.Key, out var provider))
                {
                    continue;
                }

                var accountLookup = providerAccounts.ToDictionary(
                    account => account.AccountNumber,
                    StringComparer.OrdinalIgnoreCase);
                var result = await provider.QueryTransactionsAsync(
                    new ZInTransactionFilter
                    {
                        AccountNumbers = accountLookup.Keys.ToList(),
                        Flow = ZInTransactionFlow.MoneyIn
                    },
                    ct);

                contributions.AddRange(result.Transactions
                    .Where(transaction =>
                        transaction.MoneyIn.HasValue &&
                        accountLookup.ContainsKey(transaction.AccountNumber))
                    .Select(transaction => new SavingsContribution(
                        transaction.AccountNumber,
                        accountLookup[transaction.AccountNumber].Name,
                        transaction.Date,
                        Math.Abs(transaction.MoneyIn!.Value))));
            }

            return contributions
                .OrderBy(contribution => contribution.Date)
                .ThenBy(contribution => contribution.AccountName)
                .ToList();
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<SavingsAccountMovement>> GetAccountMovementsAsync(
            CancellationToken ct = default)
        {
            var savingsAccounts = await GetSavingsAccountRecordsAsync(ct);
            if (savingsAccounts.Count == 0)
            {
                return [];
            }

            var movements = new List<SavingsAccountMovement>();
            foreach (var providerAccounts in savingsAccounts.GroupBy(
                         account => account.Provider,
                         StringComparer.OrdinalIgnoreCase))
            {
                if (!_providers.TryGetValue(providerAccounts.Key, out var provider))
                {
                    continue;
                }

                var accountLookup = providerAccounts.ToDictionary(
                    account => account.AccountNumber,
                    StringComparer.OrdinalIgnoreCase);
                var result = await provider.QueryTransactionsAsync(
                    new ZInTransactionFilter
                    {
                        AccountNumbers = accountLookup.Keys.ToList(),
                        Sort = new ZInTransactionSort(
                            ZInTransactionSortBy.Date,
                            TransactionSortDirection.Ascending)
                    },
                    ct);

                movements.AddRange(result.Transactions
                    .Where(transaction =>
                        accountLookup.ContainsKey(transaction.AccountNumber) &&
                        ((transaction.IsReportable &&
                          (transaction.MoneyIn.HasValue ||
                           transaction.MoneyOut.HasValue ||
                           transaction.Balance.HasValue)) ||
                         (!transaction.ParentTransactionId.HasValue && transaction.Fee.HasValue)))
                    .Select(transaction => new SavingsAccountMovement(
                        transaction.AccountNumber,
                        accountLookup[transaction.AccountNumber].Name,
                        transaction.Date,
                        transaction.IsSplitParent ? null : transaction.MoneyIn,
                        transaction.IsSplitParent ? null : transaction.MoneyOut,
                        transaction.Fee,
                        transaction.IsSplitParent ? null : transaction.Balance)));
            }

            return movements
                .OrderBy(movement => movement.Date)
                .ThenBy(movement => movement.AccountName)
                .ToList();
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<SavingsGoal>> GetGoalsAsync(CancellationToken ct = default)
        {
            return await GetGoalsAsync(null, ct);
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<SavingsGoal>> GetGoalsAsOfAsync(
            DateTime asOfDate,
            CancellationToken ct = default)
        {
            return await GetGoalsAsync(asOfDate.Date, ct);
        }

        /// <inheritdoc />
        public Task<IReadOnlyList<SavingsGoal>> GetGoalsForApprovalAsync(CancellationToken ct = default)
        {
            return GetGoalsAsync(null, ct, refreshStatuses: false);
        }

        private async Task<IReadOnlyList<SavingsGoal>> GetGoalsAsync(
            DateTime? asOfDate,
            CancellationToken ct,
            bool refreshStatuses = true)
        {
            var query = refreshStatuses ? _savingsDb.Goals.AsTracking() : _savingsDb.Goals.AsNoTrackingWithIdentityResolution();
            var goals = await query
                .Include(goal => goal.Targets)
                .ThenInclude(target => target.Allocations)
                .Include(goal => goal.AllocationCommits)
                .ThenInclude(commit => commit.Allocations)
                .Where(goal => goal.UserId == _currentUser.UserId)
                .OrderByDescending(goal => goal.CreatedAtUtc)
                .ThenBy(goal => goal.Name)
                .ToListAsync(ct);

            var savingsAccounts = await GetSavingsAccountLookupAsync(ct);
            if (refreshStatuses)
            {
                await RefreshGoalStatusesAsync(goals, savingsAccounts, ct);
            }

            return goals
                .Select(goal => MapGoal(goal, savingsAccounts, asOfDate))
                .ToList();
        }

        /// <inheritdoc />
        public async Task<SavingsGoal> CreateGoalAsync(CreateSavingsGoalRequest request, CancellationToken ct = default)
        {
            var savingsAccounts = await GetSavingsAccountLookupAsync(ct);
            var accountNumber = ValidateAccountNumber(request.AccountNumber, savingsAccounts);

            if (string.IsNullOrWhiteSpace(request.Name))
            {
                throw new InvalidOperationException("Savings goal name is required.");
            }

            if (request.TargetAmount <= 0m)
            {
                throw new InvalidOperationException("Savings goal amount must be greater than zero.");
            }

            var (startDate, targetDate) = NormalizeGoalPeriod(request.StartDate, request.TargetDate);

            var goals = await _savingsDb.Goals
                .Include(goal => goal.Targets)
                .ThenInclude(target => target.Allocations)
                .Include(goal => goal.AllocationCommits)
                .ThenInclude(commit => commit.Allocations)
                .Where(goal =>
                    goal.UserId == _currentUser.UserId &&
                    goal.AccountNumber == accountNumber)
                .ToListAsync(ct);

            await RefreshGoalStatusesAsync(goals, savingsAccounts, ct);

            var overlappingGoal = goals.FirstOrDefault(goal =>
                    goal.Status == GoalInProgress &&
                    goal.StartDate.Date <= targetDate.Date &&
                    goal.TargetDate.Date >= startDate.Date);
            if (overlappingGoal != null)
            {
                throw new InvalidOperationException(GetGoalOverlapMessage(overlappingGoal));
            }

            var goal = new SavingsGoalEntity
            {
                UserId = _currentUser.UserId,
                AccountNumber = accountNumber,
                Name = request.Name.Trim(),
                Status = GoalInProgress,
                TargetAmount = request.TargetAmount,
                OpeningBalance = savingsAccounts[accountNumber].CurrentBalance,
                AutoCommitAllocations = false,
                StartDate = startDate,
                TargetDate = targetDate,
                CreatedAtUtc = _timeProvider.GetUtcNow().UtcDateTime
            };

            _savingsDb.Goals.Add(goal);
            await _savingsDb.SaveChangesAsync(ct);

            return MapGoal(goal, savingsAccounts);
        }

        /// <inheritdoc />
        public async Task<SavingsGoal> UpdateGoalAsync(
            int goalId,
            UpdateSavingsGoalRequest request,
            CancellationToken ct = default)
        {
            var savingsAccounts = await GetSavingsAccountLookupAsync(ct);
            var goal = await _savingsDb.Goals
                .Include(goal => goal.Targets)
                .ThenInclude(target => target.Allocations)
                .Include(goal => goal.AllocationCommits)
                .ThenInclude(commit => commit.Allocations)
                .FirstOrDefaultAsync(goal =>
                    goal.UserId == _currentUser.UserId &&
                    goal.Id == goalId,
                    ct);

            if (goal == null)
            {
                throw new InvalidOperationException("Savings goal not found.");
            }

            var goals = await _savingsDb.Goals
                .Include(item => item.Targets)
                .ThenInclude(target => target.Allocations)
                .Include(item => item.AllocationCommits)
                .ThenInclude(commit => commit.Allocations)
                .Where(item =>
                    item.UserId == _currentUser.UserId &&
                    item.AccountNumber == goal.AccountNumber)
                .ToListAsync(ct);

            await RefreshGoalStatusesAsync(goals, savingsAccounts, ct);

            if (goal.Status != GoalInProgress)
            {
                throw new InvalidOperationException("Only an in-progress savings goal can be edited.");
            }

            if (string.IsNullOrWhiteSpace(request.Name))
            {
                throw new InvalidOperationException("Savings goal name is required.");
            }

            if (request.TargetAmount <= 0m)
            {
                throw new InvalidOperationException("Savings goal amount must be greater than zero.");
            }

            var savedAmount = GetGoalSavedAmount(goal, savingsAccounts);
            if (request.TargetAmount < savedAmount)
            {
                throw new InvalidOperationException("Savings goal amount cannot be less than the amount already saved.");
            }

            var targetAmount = goal.Targets.Sum(target => target.TargetAmount);
            if (request.TargetAmount < targetAmount)
            {
                throw new InvalidOperationException("Savings goal amount cannot be less than its existing target amounts.");
            }

            var (startDate, targetDate) = NormalizeGoalPeriod(request.StartDate, request.TargetDate);
            var overlappingGoal = goals.FirstOrDefault(item =>
                    item.Id != goalId &&
                    item.Status == GoalInProgress &&
                    item.StartDate.Date <= targetDate.Date &&
                    item.TargetDate.Date >= startDate.Date);
            if (overlappingGoal != null)
            {
                throw new InvalidOperationException(GetGoalOverlapMessage(overlappingGoal));
            }

            goal.Name = request.Name.Trim();
            goal.TargetAmount = request.TargetAmount;
            goal.StartDate = startDate;
            goal.TargetDate = targetDate;

            await _savingsDb.SaveChangesAsync(ct);

            return MapGoal(goal, savingsAccounts);
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<SavingsTarget>> GetTargetsAsync(CancellationToken ct = default)
        {
            var goals = await _savingsDb.Goals
                .AsNoTracking()
                .Include(goal => goal.Targets)
                .ThenInclude(target => target.Allocations)
                .Include(goal => goal.AllocationCommits)
                .ThenInclude(commit => commit.Allocations)
                .Where(goal => goal.UserId == _currentUser.UserId)
                .ToListAsync(ct);

            var savingsAccounts = await GetSavingsAccountLookupAsync(ct);

            return goals
                .SelectMany(goal => MapTargets(goal, savingsAccounts))
                .OrderBy(target => target.TargetDate)
                .ThenBy(target => target.Name)
                .ToList();
        }

        /// <inheritdoc />
        public async Task<SavingsTarget> CreateTargetAsync(CreateSavingsTargetRequest request, CancellationToken ct = default)
        {
            var savingsAccounts = await GetSavingsAccountLookupAsync(ct);
            var accountNumber = ValidateAccountNumber(request.AccountNumber, savingsAccounts);
            var activeGoal = await GetGoalEntityAsync(request.GoalId, accountNumber, savingsAccounts, ct);

            if (activeGoal == null)
            {
                throw new InvalidOperationException("Create an active savings goal for this account before adding targets.");
            }

            var targetDate = NormalizeTargetDate(request.TargetDate, activeGoal);
            ValidateTarget(
                request.Name,
                request.TargetAmount,
                targetDate,
                activeGoal);

            var targetDates = GetTargetDates(targetDate, activeGoal, request.DuplicateForRemainingMonths);
            foreach (var date in targetDates)
            {
                ValidateTarget(request.Name, request.TargetAmount, date, activeGoal);
            }

            ValidateTargetAmount(activeGoal, request.TargetAmount * targetDates.Count, null);
            EnsureTargetMonthsAreAvailable(activeGoal, targetDates);

            var targets = targetDates
                .Select(date => new SavingsTargetEntity
                {
                    GoalId = activeGoal.Id,
                    Goal = activeGoal,
                    UserId = _currentUser.UserId,
                    AccountNumber = accountNumber,
                    Name = request.Name.Trim(),
                    TargetAmount = request.TargetAmount,
                    TargetDate = date,
                    CreatedAtUtc = _timeProvider.GetUtcNow().UtcDateTime
                })
                .ToList();

            foreach (var target in targets)
            {
                activeGoal.Targets.Add(target);
            }

            _savingsDb.Targets.AddRange(targets);
            await _savingsDb.SaveChangesAsync(ct);
            await RefreshGoalStatusesAsync(savingsAccounts, accountNumber, ct);

            return MapTargets(activeGoal, savingsAccounts)
                .First(savedTarget => savedTarget.Id == targets[0].Id);
        }

        /// <inheritdoc />
        public async Task<SavingsTarget> UpdateTargetAsync(
            int id,
            UpdateSavingsTargetRequest request,
            CancellationToken ct = default)
        {
            var savingsAccounts = await GetSavingsAccountLookupAsync(ct);
            var target = await _savingsDb.Targets
                .Include(target => target.Goal)
                .ThenInclude(goal => goal.Targets)
                .ThenInclude(goalTarget => goalTarget.Allocations)
                .Include(target => target.Goal)
                .ThenInclude(goal => goal.AllocationCommits)
                .ThenInclude(commit => commit.Allocations)
                .FirstOrDefaultAsync(target => target.Id == id && target.UserId == _currentUser.UserId, ct);

            if (target == null)
            {
                throw new InvalidOperationException("Savings target not found.");
            }

            var goal = MapGoal(target.Goal, savingsAccounts);
            if (goal.Status != GoalInProgress)
            {
                throw new InvalidOperationException("Targets can only be updated while the savings goal is in progress.");
            }

            var accountNumber = ValidateAccountNumber(request.AccountNumber, savingsAccounts);
            if (!string.Equals(accountNumber, target.Goal.AccountNumber, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Savings targets must stay under the account used by their goal.");
            }

            var targetDate = NormalizeTargetDate(request.TargetDate, target.Goal);
            ValidateTarget(
                request.Name,
                request.TargetAmount,
                targetDate,
                target.Goal);
            ValidateTargetAmount(target.Goal, request.TargetAmount, target.Id);
            EnsureTargetMonthsAreAvailable(target.Goal, [targetDate], target.Id);

            target.AccountNumber = accountNumber;
            target.Name = request.Name.Trim();
            target.TargetAmount = request.TargetAmount;
            target.TargetDate = targetDate;

            await _savingsDb.SaveChangesAsync(ct);
            await RefreshGoalStatusesAsync(savingsAccounts, accountNumber, ct);

            return MapTargets(target.Goal, savingsAccounts)
                .First(savedTarget => savedTarget.Id == target.Id);
        }

        /// <inheritdoc />
        public async Task DeleteTargetAsync(int id, CancellationToken ct = default)
        {
            var savingsAccounts = await GetSavingsAccountLookupAsync(ct);
            var target = await _savingsDb.Targets
                .Include(target => target.Goal)
                .ThenInclude(goal => goal.Targets)
                .ThenInclude(goalTarget => goalTarget.Allocations)
                .Include(target => target.Goal)
                .ThenInclude(goal => goal.AllocationCommits)
                .ThenInclude(commit => commit.Allocations)
                .FirstOrDefaultAsync(target => target.Id == id && target.UserId == _currentUser.UserId, ct);

            if (target == null)
            {
                return;
            }

            var goal = MapGoal(target.Goal, savingsAccounts);
            if (goal.Status != GoalInProgress)
            {
                throw new InvalidOperationException("Targets can only be removed while the savings goal is in progress.");
            }

            _savingsDb.Targets.Remove(target);
            await _savingsDb.SaveChangesAsync(ct);
            await RefreshGoalStatusesAsync(savingsAccounts, target.Goal.AccountNumber, ct);
        }

        /// <inheritdoc />
        public Task<SavingsGoal> CommitAllocationAsync(
            int goalId,
            CommitSavingsAllocationRequest request,
            CancellationToken ct = default)
        {
            return CommitAllocationCoreAsync(goalId, request, preserveSettings: false, ct);
        }

        /// <inheritdoc />
        public Task<SavingsGoal> CommitApprovedAllocationAsync(
            int goalId,
            SavingsTargetAllocation allocation,
            CancellationToken ct = default)
        {
            return CommitAllocationCoreAsync(goalId,
                new CommitSavingsAllocationRequest(false, false, [allocation]), preserveSettings: true, ct);
        }

        private async Task<SavingsGoal> CommitAllocationCoreAsync(
            int goalId,
            CommitSavingsAllocationRequest request,
            bool preserveSettings,
            CancellationToken ct)
        {
            var savingsAccounts = await GetSavingsAccountLookupAsync(ct);
            var goal = await GetGoalForAllocationAsync(goalId, ct);

            if (goal.Status != GoalInProgress ||
                (preserveSettings && (goal.TargetDate.Date < _timeProvider.GetUtcNow().UtcDateTime.Date || !savingsAccounts.ContainsKey(goal.AccountNumber))))
            {
                throw new InvalidOperationException("Allocations can only be committed while the savings goal is in progress.");
            }

            var currentBalance = GetCurrentBalance(goal, savingsAccounts);
            var budget = GetAllocationBudget(goal, currentBalance);
            if (budget <= 0m)
            {
                if (preserveSettings)
                {
                    throw new InvalidOperationException("No available amount remains to allocate.");
                }

                goal.AutoCommitAllocations = request.AutoCommitAllocations;
                await _savingsDb.SaveChangesAsync(ct);
                return MapGoal(goal, savingsAccounts);
            }

            var allocations = request.UseAutomaticAllocation
                ? GetAutomaticAllocations(goal, budget)
                : ValidateManualAllocations(goal, request.Allocations, budget);

            if (!preserveSettings)
            {
                goal.AutoCommitAllocations = request.AutoCommitAllocations;
            }

            AddAllocationCommit(goal, allocations, budget, currentBalance, request.UseAutomaticAllocation);
            await _savingsDb.SaveChangesAsync(ct);
            if (!preserveSettings)
            {
                await RefreshGoalStatusesAsync(savingsAccounts, goal.AccountNumber, ct);
            }

            return MapGoal(goal, savingsAccounts);
        }

        /// <inheritdoc />
        public async Task<SavingsGoal> CloseGoalAsync(int goalId, CancellationToken ct = default)
        {
            var savingsAccounts = await GetSavingsAccountLookupAsync(ct);
            var goal = await GetGoalForAllocationAsync(goalId, ct);

            if (goal.Status != GoalInProgress)
            {
                throw new InvalidOperationException("Only an in-progress savings goal can be closed.");
            }

            if (GetGoalSavedAmount(goal, savingsAccounts) < goal.TargetAmount)
            {
                throw new InvalidOperationException("A savings goal can only be closed once its target amount has been met.");
            }

            goal.ClosingBalance = GetCurrentBalance(goal, savingsAccounts);
            goal.Status = GoalMet;
            goal.CompletedAtUtc = _timeProvider.GetUtcNow().UtcDateTime;

            await _savingsDb.SaveChangesAsync(ct);

            return MapGoal(goal, savingsAccounts);
        }

        /// <inheritdoc />
        public async Task DeleteUserDataAsync(string userId, CancellationToken ct = default)
        {
            _logger.LogInformation("Deleting savings data for {UserId}.", userId);

            if (Transaction.Current != null)
            {
                await DeleteUserDataCoreAsync(userId, ct);
                return;
            }

            await using var transaction = await _savingsDb.Database.BeginTransactionAsync(ct);
            try
            {
                await DeleteUserDataCoreAsync(userId, ct);
                await transaction.CommitAsync(ct);
            }
            catch
            {
                await transaction.RollbackAsync(ct);
                throw;
            }
        }

        /// <inheritdoc />
        public async Task DeleteAccountDataAsync(string accountNumber, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(accountNumber))
                throw new InvalidOperationException("Account number is required.");

            if (Transaction.Current != null)
            {
                await DeleteAccountDataCoreAsync(accountNumber, ct);
                return;
            }

            await using var transaction = await _savingsDb.Database.BeginTransactionAsync(ct);
            try
            {
                await DeleteAccountDataCoreAsync(accountNumber, ct);
                await transaction.CommitAsync(ct);
            }
            catch
            {
                await transaction.RollbackAsync(ct);
                throw;
            }
        }

        private Task<int> DeleteAccountDataCoreAsync(string accountNumber, CancellationToken ct) =>
            _savingsDb.Goals
                .Where(goal => goal.UserId == _currentUser.UserId && goal.AccountNumber == accountNumber)
                .ExecuteDeleteAsync(ct);

        private async Task DeleteUserDataCoreAsync(string userId, CancellationToken ct)
        {
            await _savingsDb.Goals
                .Where(goal => goal.UserId == userId)
                .ExecuteDeleteAsync(ct);
        }

        private async Task<SavingsGoalEntity> GetGoalForAllocationAsync(int goalId, CancellationToken ct)
        {
            var goal = await _savingsDb.Goals
                .Include(goal => goal.Targets)
                .ThenInclude(target => target.Allocations)
                .Include(goal => goal.AllocationCommits)
                .ThenInclude(commit => commit.Allocations)
                .FirstOrDefaultAsync(goal => goal.Id == goalId && goal.UserId == _currentUser.UserId, ct);

            return goal ?? throw new InvalidOperationException("Savings goal not found.");
        }

        private async Task<SavingsGoalEntity?> GetGoalEntityAsync(
            int goalId,
            string accountNumber,
            IReadOnlyDictionary<string, SavingsAccountInfo> savingsAccounts,
            CancellationToken ct)
        {
            var goals = await _savingsDb.Goals
                .Include(goal => goal.Targets)
                .ThenInclude(target => target.Allocations)
                .Include(goal => goal.AllocationCommits)
                .ThenInclude(commit => commit.Allocations)
                .Where(goal =>
                    goal.UserId == _currentUser.UserId &&
                    goal.AccountNumber == accountNumber &&
                    goal.Id == goalId)
                .ToListAsync(ct);

            await RefreshGoalStatusesAsync(goals, savingsAccounts, ct);

            return goals.FirstOrDefault(goal => goal.Status == GoalInProgress);
        }

        private async Task<IReadOnlyDictionary<string, SavingsAccountInfo>> GetSavingsAccountLookupAsync(CancellationToken ct)
        {
            var accounts = await GetSavingsAccountsAsync(ct);

            return accounts.ToDictionary(
                account => account.AccountNumber,
                StringComparer.OrdinalIgnoreCase);
        }

        private async Task<IReadOnlyList<ZInAccount>> GetSavingsAccountRecordsAsync(CancellationToken ct)
        {
            var accounts = new List<ZInAccount>();
            foreach (var provider in _providers.Values)
            {
                accounts.AddRange(await provider.GetAccountsAsync(ct));
            }

            return accounts
                .Where(account => account.Kind == ZInAccountKind.Savings)
                .OrderBy(account => account.Provider)
                .ThenBy(account => account.Name)
                .ThenBy(account => account.AccountNumber)
                .ToList();
        }

        private static string ValidateAccountNumber(
            string accountNumber,
            IReadOnlyDictionary<string, SavingsAccountInfo> savingsAccounts)
        {
            if (string.IsNullOrWhiteSpace(accountNumber))
            {
                throw new InvalidOperationException("Savings account is required.");
            }

            var cleanAccountNumber = accountNumber.Trim();
            if (!savingsAccounts.ContainsKey(cleanAccountNumber))
            {
                throw new InvalidOperationException("Select an imported Discovery savings account.");
            }

            return cleanAccountNumber;
        }

        private void ValidateTarget(
            string name,
            decimal targetAmount,
            DateTime targetDate,
            SavingsGoalEntity goal)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new InvalidOperationException("Savings target name is required.");
            }

            if (targetAmount <= 0m)
            {
                throw new InvalidOperationException("Savings target amount must be greater than zero.");
            }

            if (targetDate.Date < _timeProvider.GetUtcNow().UtcDateTime.Date)
            {
                throw new InvalidOperationException("Savings target date cannot be in the past.");
            }

            if (targetDate.Date > goal.TargetDate.Date)
            {
                throw new InvalidOperationException("Savings target date cannot be after the goal date.");
            }

            if (targetDate.Date < goal.StartDate.Date)
            {
                throw new InvalidOperationException("Savings target date cannot be before the goal start date.");
            }
        }

        private static void ValidateTargetAmount(
            SavingsGoalEntity goal,
            decimal targetAmount,
            int? existingTargetId)
        {
            var otherTargetsAmount = goal.Targets
                .Where(target => !existingTargetId.HasValue || target.Id != existingTargetId.Value)
                .Sum(target => target.TargetAmount);

            if (otherTargetsAmount + targetAmount > goal.TargetAmount)
            {
                throw new InvalidOperationException("Savings targets cannot exceed the goal amount.");
            }
        }

        private static DateTime NormalizeTargetDate(
            DateTime targetDate,
            SavingsGoalEntity goal)
        {
            return new DateTime(
                goal.TargetDate.Year,
                targetDate.Month,
                DateTime.DaysInMonth(goal.TargetDate.Year, targetDate.Month),
                0,
                0,
                0,
                DateTimeKind.Utc);
        }

        private static IReadOnlyList<DateTime> GetTargetDates(
            DateTime targetDate,
            SavingsGoalEntity goal,
            bool duplicateForRemainingMonths)
        {
            if (!duplicateForRemainingMonths)
            {
                return [targetDate];
            }

            var goalStartDate = new DateTime(
                goal.StartDate.Year,
                goal.StartDate.Month,
                1,
                0,
                0,
                0,
                DateTimeKind.Utc);
            var goalMonthCount = ((goal.TargetDate.Year - goalStartDate.Year) * 12) +
                goal.TargetDate.Month - goalStartDate.Month + 1;

            return Enumerable
                .Range(0, goalMonthCount)
                .Select(monthOffset =>
                {
                    var monthDate = goalStartDate.AddMonths(monthOffset);
                    return new DateTime(
                        monthDate.Year,
                        monthDate.Month,
                        DateTime.DaysInMonth(monthDate.Year, monthDate.Month),
                        0,
                        0,
                        0,
                        DateTimeKind.Utc);
                })
                .ToList();
        }

        private static void EnsureTargetMonthsAreAvailable(
            SavingsGoalEntity goal,
            IReadOnlyList<DateTime> targetDates,
            int? existingTargetId = null)
        {
            if (targetDates.Any(targetDate => goal.Targets.Any(target =>
                    (!existingTargetId.HasValue || target.Id != existingTargetId.Value) &&
                    target.TargetDate.Year == targetDate.Year &&
                    target.TargetDate.Month == targetDate.Month)))
            {
                throw new InvalidOperationException("Savings target period overlaps an existing target. Choose a different target month.");
            }

            if (targetDates
                .GroupBy(targetDate => new { targetDate.Year, targetDate.Month })
                .Any(group => group.Count() > 1))
            {
                throw new InvalidOperationException("Savings target period overlaps another target in the same request.");
            }
        }

        private static string GetGoalOverlapMessage(SavingsGoalEntity goal)
        {
            return $"Savings goal period overlaps existing active goal \"{goal.Name}\" for this account. Choose a different start or due month.";
        }

        private (DateTime StartDate, DateTime TargetDate) NormalizeGoalPeriod(
            DateTime startDate,
            DateTime targetDate)
        {
            var currentYear = _timeProvider.GetUtcNow().UtcDateTime.Year;
            if (startDate.Year != currentYear || targetDate.Year != currentYear)
            {
                throw new InvalidOperationException("Savings goal start and due months must be in the current year.");
            }

            var normalizedStartDate = new DateTime(
                startDate.Year,
                startDate.Month,
                1,
                0,
                0,
                0,
                DateTimeKind.Utc);
            var normalizedTargetDate = new DateTime(
                targetDate.Year,
                targetDate.Month,
                DateTime.DaysInMonth(targetDate.Year, targetDate.Month),
                0,
                0,
                0,
                DateTimeKind.Utc);

            if (normalizedStartDate > normalizedTargetDate)
            {
                throw new InvalidOperationException("Savings goal start month cannot be after the due month.");
            }

            if (normalizedStartDate.Date < _timeProvider.GetUtcNow().UtcDateTime.Date)
            {
                throw new InvalidOperationException("Savings goal start month cannot be in the past.");
            }

            if (normalizedTargetDate.Date < _timeProvider.GetUtcNow().UtcDateTime.Date)
            {
                throw new InvalidOperationException("Savings goal due month cannot be in the past.");
            }

            return (normalizedStartDate, normalizedTargetDate);
        }

        private SavingsGoal MapGoal(
            SavingsGoalEntity goal,
            IReadOnlyDictionary<string, SavingsAccountInfo> savingsAccounts,
            DateTime? asOfDate = null)
        {
            var targets = MapTargets(goal, savingsAccounts, asOfDate);
            var savedAmount = GetGoalSavedAmount(goal, savingsAccounts, asOfDate);
            var currentBalance = GetCurrentBalance(goal, savingsAccounts);

            return _mapper.Map<SavingsGoal>(new SavingsGoalMappingSource(
                goal,
                savedAmount,
                GetAllocationBudget(goal, currentBalance),
                targets,
                savingsAccounts));
        }

        private async Task RefreshGoalStatusesAsync(
            IReadOnlyDictionary<string, SavingsAccountInfo> savingsAccounts,
            string accountNumber,
            CancellationToken ct)
        {
            var goals = await _savingsDb.Goals
                .Include(goal => goal.Targets)
                .ThenInclude(target => target.Allocations)
                .Include(goal => goal.AllocationCommits)
                .ThenInclude(commit => commit.Allocations)
                .Where(goal =>
                    goal.UserId == _currentUser.UserId &&
                    goal.AccountNumber == accountNumber)
                .ToListAsync(ct);

            await RefreshGoalStatusesAsync(goals, savingsAccounts, ct);
        }

        private async Task RefreshGoalStatusesAsync(
            IReadOnlyList<SavingsGoalEntity> goals,
            IReadOnlyDictionary<string, SavingsAccountInfo> savingsAccounts,
            CancellationToken ct)
        {
            var hasChanges = false;

            foreach (var goal in goals)
            {
                if (goal.Status != GoalInProgress)
                {
                    continue;
                }

                if (AutoCommitAllocationIfEnabled(goal, savingsAccounts))
                {
                    hasChanges = true;
                }

                if (CaptureClosingBalance(goal, savingsAccounts))
                {
                    hasChanges = true;
                }

                var status = GetGoalStatus(goal, savingsAccounts);
                if (goal.Status == status)
                {
                    continue;
                }

                goal.Status = status;
                if (status != GoalInProgress && !goal.CompletedAtUtc.HasValue)
                {
                    goal.CompletedAtUtc = _timeProvider.GetUtcNow().UtcDateTime;
                }

                hasChanges = true;
            }

            if (hasChanges)
            {
                await _savingsDb.SaveChangesAsync(ct);
            }
        }

        private string GetGoalStatus(
            SavingsGoalEntity goal,
            IReadOnlyDictionary<string, SavingsAccountInfo> savingsAccounts)
        {
            var savedAmount = GetGoalSavedAmount(goal, savingsAccounts);

            if (goal.TargetDate.Date >= _timeProvider.GetUtcNow().UtcDateTime.Date)
            {
                return GoalInProgress;
            }

            if (goal.TargetAmount > 0m && savedAmount >= goal.TargetAmount)
            {
                return GoalMet;
            }

            return GoalFailed;
        }

        private List<SavingsTarget> MapTargets(
            SavingsGoalEntity goal,
            IReadOnlyDictionary<string, SavingsAccountInfo> savingsAccounts,
            DateTime? asOfDate = null)
        {
            return GetOrderedTargets(goal)
                .Select(target => _mapper.Map<SavingsTarget>(new SavingsTargetMappingSource(
                    target,
                    target.AccountNumber ?? string.Empty,
                    GetTargetAllocatedAmount(target, asOfDate),
                    savingsAccounts)))
                .ToList();
        }

        private static IEnumerable<SavingsTargetEntity> GetOrderedTargets(SavingsGoalEntity goal)
        {
            return goal.Targets
                .OrderBy(target => target.TargetAmount)
                .ThenBy(target => target.TargetDate)
                .ThenBy(target => target.CreatedAtUtc)
                .ThenBy(target => target.Name);
        }

        private static decimal GetGoalSavedAmount(
            SavingsGoalEntity goal,
            IReadOnlyDictionary<string, SavingsAccountInfo> savingsAccounts,
            DateTime? asOfDate = null)
        {
            if (!savingsAccounts.TryGetValue(goal.AccountNumber, out var account))
            {
                return 0m;
            }

            return goal.Targets.Sum(target => GetTargetAllocatedAmount(target, asOfDate));
        }

        private static decimal GetTargetAllocatedAmount(
            SavingsTargetEntity target,
            DateTime? asOfDate = null)
        {
            var allocations = target.Allocations.AsEnumerable();
            if (asOfDate.HasValue)
            {
                var exclusiveEnd = asOfDate.Value.Date.AddDays(1);
                allocations = allocations.Where(allocation => allocation.CreatedAtUtc < exclusiveEnd);
            }

            return allocations.Sum(allocation => allocation.Amount);
        }

        private static decimal GetCurrentBalance(
            SavingsGoalEntity goal,
            IReadOnlyDictionary<string, SavingsAccountInfo> savingsAccounts)
        {
            return savingsAccounts.TryGetValue(goal.AccountNumber, out var account)
                ? account.CurrentBalance
                : goal.OpeningBalance;
        }

        private static decimal GetLastCommittedBalance(SavingsGoalEntity goal)
        {
            return goal.AllocationCommits
                .OrderByDescending(commit => commit.CreatedAtUtc)
                .ThenByDescending(commit => commit.Id)
                .FirstOrDefault()?.CommittedBalance ?? goal.OpeningBalance;
        }

        private static decimal GetAllocationBudget(SavingsGoalEntity goal, decimal currentBalance)
        {
            return Math.Max(0m, currentBalance - GetLastCommittedBalance(goal));
        }

        private static IReadOnlyList<SavingsTargetAllocation> GetAutomaticAllocations(
            SavingsGoalEntity goal,
            decimal budget)
        {
            var remainingBudget = budget;
            var allocations = new List<SavingsTargetAllocation>();

            foreach (var target in GetOrderedTargets(goal))
            {
                if (remainingBudget <= 0m)
                {
                    break;
                }

                var remainingTargetAmount = Math.Max(0m, target.TargetAmount - GetTargetAllocatedAmount(target));
                if (remainingTargetAmount <= 0m)
                {
                    continue;
                }

                var amount = Math.Min(remainingBudget, remainingTargetAmount);
                allocations.Add(new SavingsTargetAllocation(target.Id, amount));
                remainingBudget -= amount;
            }

            return allocations;
        }

        private static IReadOnlyList<SavingsTargetAllocation> ValidateManualAllocations(
            SavingsGoalEntity goal,
            IReadOnlyList<SavingsTargetAllocation> allocations,
            decimal budget)
        {
            var targetLookup = goal.Targets.ToDictionary(target => target.Id);
            var cleanAllocations = allocations
                .Where(allocation => allocation.Amount > 0m)
                .GroupBy(allocation => allocation.TargetId)
                .Select(group => new SavingsTargetAllocation(group.Key, group.Sum(allocation => allocation.Amount)))
                .ToList();

            var allocatedAmount = cleanAllocations.Sum(allocation => allocation.Amount);
            if (allocatedAmount <= 0m)
            {
                throw new InvalidOperationException("Allocate an amount before committing.");
            }

            if (allocatedAmount > budget)
            {
                throw new InvalidOperationException("Allocated amount cannot exceed the available allocation amount.");
            }

            foreach (var allocation in cleanAllocations)
            {
                if (!targetLookup.TryGetValue(allocation.TargetId, out var target))
                {
                    throw new InvalidOperationException("Allocation contains an unknown savings target.");
                }

                var remainingTargetAmount = target.TargetAmount - GetTargetAllocatedAmount(target);
                if (allocation.Amount > remainingTargetAmount)
                {
                    throw new InvalidOperationException("Allocation cannot exceed the remaining target amount.");
                }
            }

            return cleanAllocations;
        }

        private void AddAllocationCommit(
            SavingsGoalEntity goal,
            IReadOnlyList<SavingsTargetAllocation> allocations,
            decimal budget,
            decimal currentBalance,
            bool isAutomatic)
        {
            var committedAmount = allocations.Sum(allocation => allocation.Amount);
            if (committedAmount <= 0m)
            {
                return;
            }

            var commit = new SavingsAllocationCommitEntity
            {
                GoalId = goal.Id,
                Goal = goal,
                UserId = goal.UserId,
                AccountNumber = goal.AccountNumber,
                Amount = committedAmount,
                CommittedBalance = currentBalance - (budget - committedAmount),
                IsAutomatic = isAutomatic,
                CreatedAtUtc = _timeProvider.GetUtcNow().UtcDateTime
            };

            foreach (var allocation in allocations)
            {
                var allocationEntity = new SavingsAllocationEntity
                {
                    Commit = commit,
                    TargetId = allocation.TargetId,
                    UserId = goal.UserId,
                    Amount = allocation.Amount,
                    CreatedAtUtc = commit.CreatedAtUtc
                };

                commit.Allocations.Add(allocationEntity);

                var target = goal.Targets.FirstOrDefault(goalTarget => goalTarget.Id == allocation.TargetId);
                target?.Allocations.Add(allocationEntity);
            }

            goal.AllocationCommits.Add(commit);
        }

        private bool AutoCommitAllocationIfEnabled(
            SavingsGoalEntity goal,
            IReadOnlyDictionary<string, SavingsAccountInfo> savingsAccounts)
        {
            if (!goal.AutoCommitAllocations || goal.Status != GoalInProgress)
            {
                return false;
            }

            var currentBalance = GetCurrentBalance(goal, savingsAccounts);
            var budget = GetAllocationBudget(goal, currentBalance);
            if (budget <= 0m)
            {
                return false;
            }

            var allocations = GetAutomaticAllocations(goal, budget);
            if (allocations.Count == 0)
            {
                return false;
            }

            AddAllocationCommit(goal, allocations, budget, currentBalance, isAutomatic: true);
            return true;
        }

        private bool CaptureClosingBalance(
            SavingsGoalEntity goal,
            IReadOnlyDictionary<string, SavingsAccountInfo> savingsAccounts)
        {
            if (goal.ClosingBalance.HasValue ||
                goal.TargetDate.Date >= _timeProvider.GetUtcNow().UtcDateTime.Date)
            {
                return false;
            }

            goal.ClosingBalance = savingsAccounts.TryGetValue(goal.AccountNumber, out var account)
                ? account.CurrentBalance
                : 0m;

            return true;
        }

        private string GetGoalStatus(IReadOnlyList<SavingsTarget> targets)
        {
            if (targets.Count > 0 &&
                targets.All(target => GetProgressPercentage(target) >= 100m))
            {
                return GoalMet;
            }

            if (targets.Any(target =>
                    target.TargetDate.Date < _timeProvider.GetUtcNow().UtcDateTime.Date &&
                    GetProgressPercentage(target) < 100m))
            {
                return GoalFailed;
            }

            return GoalInProgress;
        }

        private static decimal GetProgressPercentage(SavingsTarget target)
        {
            return target.TargetAmount <= 0m ? 0m : Math.Min(100m, target.SavedAmount / target.TargetAmount * 100m);
        }

        private static DateTime AsUtcDate(DateTime value)
        {
            return DateTime.SpecifyKind(value.Date, DateTimeKind.Utc);
        }
    }
}
