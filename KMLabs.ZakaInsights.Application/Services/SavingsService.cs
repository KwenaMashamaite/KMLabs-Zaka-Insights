using System.Transactions;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Security;
using KMLabs.ZakaInsights.DataAccess.Savings.Context;
using KMLabs.ZakaInsights.DTOs.Savings;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SavingsGoalEntity = KMLabs.ZakaInsights.DataAccess.Savings.Entities.SavingsGoal;
using SavingsTargetEntity = KMLabs.ZakaInsights.DataAccess.Savings.Entities.SavingsTarget;

namespace KMLabs.ZakaInsights.Application.Services
{
    /// <inheritdoc />
    public sealed class SavingsService : ISavingsService
    {
        private const string GoalMet = "Met";
        private const string GoalFailed = "Failed";
        private const string GoalInProgress = "In progress";

        private readonly SavingsDbContext _savingsDb;
        private readonly IDiscoveryBankService _discoveryBankService;
        private readonly ICurrentUserContext _currentUser;
        private readonly ILogger<SavingsService> _logger;

        public SavingsService(
            SavingsDbContext savingsDb,
            IDiscoveryBankService discoveryBankService,
            ICurrentUserContext currentUser,
            ILogger<SavingsService> logger)
        {
            _savingsDb = savingsDb;
            _discoveryBankService = discoveryBankService;
            _currentUser = currentUser;
            _logger = logger;
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<SavingsAccountInfo>> GetSavingsAccountsAsync(CancellationToken ct = default)
        {
            _logger.LogDebug("Getting savings accounts.");

            var discoveryAccounts = await _discoveryBankService.GetSavingsAccountsAsync(ct);

            return discoveryAccounts
                .OrderBy(account => account.DisplayName)
                .ToList();
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<SavingsGoal>> GetGoalsAsync(CancellationToken ct = default)
        {
            var goals = await _savingsDb.Goals
                .Include(goal => goal.Targets)
                .Where(goal => goal.UserId == _currentUser.UserId)
                .OrderByDescending(goal => goal.CreatedAtUtc)
                .ThenBy(goal => goal.Name)
                .ToListAsync(ct);

            var savingsAccounts = await GetSavingsAccountLookupAsync(ct);
            await RefreshGoalStatusesAsync(goals, savingsAccounts, ct);

            return goals
                .Select(goal => ToGoalDto(goal, savingsAccounts))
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

            var goals = await _savingsDb.Goals
                .Include(goal => goal.Targets)
                .Where(goal =>
                    goal.UserId == _currentUser.UserId &&
                    goal.AccountNumber == accountNumber)
                .ToListAsync(ct);

            await RefreshGoalStatusesAsync(goals, savingsAccounts, ct);

            if (goals.Any(goal => goal.Status == GoalInProgress))
            {
                throw new InvalidOperationException("You can only have one active savings goal per account. Create a new goal once the current goal for this account is met or failed.");
            }

            var goal = new SavingsGoalEntity
            {
                UserId = _currentUser.UserId,
                AccountNumber = accountNumber,
                Name = request.Name.Trim(),
                Status = GoalInProgress,
                CreatedAtUtc = DateTime.UtcNow
            };

            _savingsDb.Goals.Add(goal);
            await _savingsDb.SaveChangesAsync(ct);

            return ToGoalDto(goal, savingsAccounts);
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<SavingsTarget>> GetTargetsAsync(CancellationToken ct = default)
        {
            var targets = await _savingsDb.Targets
                .AsNoTracking()
                .Where(target => target.UserId == _currentUser.UserId)
                .OrderBy(target => target.TargetDate)
                .ThenBy(target => target.Name)
                .ToListAsync(ct);

            var savingsAccounts = await GetSavingsAccountLookupAsync(ct);

            return targets
                .Select(target => ToTargetDto(target, savingsAccounts))
                .ToList();
        }

        /// <inheritdoc />
        public async Task<SavingsTarget> CreateTargetAsync(CreateSavingsTargetRequest request, CancellationToken ct = default)
        {
            var savingsAccounts = await GetSavingsAccountLookupAsync(ct);
            var accountNumber = ValidateAccountNumber(request.AccountNumber, savingsAccounts);
            var activeGoal = await GetActiveGoalEntityAsync(accountNumber, savingsAccounts, ct);

            if (activeGoal == null)
            {
                throw new InvalidOperationException("Create an active savings goal for this account before adding targets.");
            }

            ValidateTarget(
                request.Name,
                request.TargetAmount,
                request.TargetDate);

            var target = new SavingsTargetEntity
            {
                GoalId = activeGoal.Id,
                UserId = _currentUser.UserId,
                AccountNumber = accountNumber,
                Name = request.Name.Trim(),
                TargetAmount = request.TargetAmount,
                TargetDate = AsUtcDate(request.TargetDate),
                CreatedAtUtc = DateTime.UtcNow
            };

            _savingsDb.Targets.Add(target);
            await _savingsDb.SaveChangesAsync(ct);
            await RefreshGoalStatusesAsync(savingsAccounts, accountNumber, ct);

            return ToTargetDto(target, savingsAccounts);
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
                .FirstOrDefaultAsync(target => target.Id == id && target.UserId == _currentUser.UserId, ct);

            if (target == null)
            {
                throw new InvalidOperationException("Savings target not found.");
            }

            var goal = ToGoalDto(target.Goal, savingsAccounts);
            if (goal.Status != GoalInProgress)
            {
                throw new InvalidOperationException("Targets can only be updated while the savings goal is in progress.");
            }

            var accountNumber = ValidateAccountNumber(request.AccountNumber, savingsAccounts);
            if (!string.Equals(accountNumber, target.Goal.AccountNumber, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Savings targets must stay under the account used by their goal.");
            }

            ValidateTarget(
                request.Name,
                request.TargetAmount,
                request.TargetDate);

            target.AccountNumber = accountNumber;
            target.Name = request.Name.Trim();
            target.TargetAmount = request.TargetAmount;
            target.TargetDate = AsUtcDate(request.TargetDate);

            await _savingsDb.SaveChangesAsync(ct);
            await RefreshGoalStatusesAsync(savingsAccounts, accountNumber, ct);

            return ToTargetDto(target, savingsAccounts);
        }

        /// <inheritdoc />
        public async Task DeleteTargetAsync(int id, CancellationToken ct = default)
        {
            var savingsAccounts = await GetSavingsAccountLookupAsync(ct);
            var target = await _savingsDb.Targets
                .Include(target => target.Goal)
                .ThenInclude(goal => goal.Targets)
                .FirstOrDefaultAsync(target => target.Id == id && target.UserId == _currentUser.UserId, ct);

            if (target == null)
            {
                return;
            }

            var goal = ToGoalDto(target.Goal, savingsAccounts);
            if (goal.Status != GoalInProgress)
            {
                throw new InvalidOperationException("Targets can only be removed while the savings goal is in progress.");
            }

            _savingsDb.Targets.Remove(target);
            await _savingsDb.SaveChangesAsync(ct);
            await RefreshGoalStatusesAsync(savingsAccounts, target.Goal.AccountNumber, ct);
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

        private async Task DeleteUserDataCoreAsync(string userId, CancellationToken ct)
        {
            await _savingsDb.Goals
                .Where(goal => goal.UserId == userId)
                .ExecuteDeleteAsync(ct);
        }

        private async Task<SavingsGoalEntity?> GetActiveGoalEntityAsync(
            string accountNumber,
            IReadOnlyDictionary<string, SavingsAccountInfo> savingsAccounts,
            CancellationToken ct)
        {
            var goals = await _savingsDb.Goals
                .Include(goal => goal.Targets)
                .Where(goal =>
                    goal.UserId == _currentUser.UserId &&
                    goal.AccountNumber == accountNumber)
                .ToListAsync(ct);

            await RefreshGoalStatusesAsync(goals, savingsAccounts, ct);

            return goals.FirstOrDefault(goal => goal.Status == GoalInProgress);
        }

        private async Task<IReadOnlyDictionary<string, SavingsAccountInfo>> GetSavingsAccountLookupAsync(CancellationToken ct)
        {
            var accounts = await _discoveryBankService.GetSavingsAccountsAsync(ct);

            return accounts.ToDictionary(
                account => account.AccountNumber,
                StringComparer.OrdinalIgnoreCase);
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

        private static void ValidateTarget(
            string name,
            decimal targetAmount,
            DateTime targetDate)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new InvalidOperationException("Savings target name is required.");
            }

            if (targetAmount <= 0m)
            {
                throw new InvalidOperationException("Savings target amount must be greater than zero.");
            }

            if (targetDate.Date < DateTime.UtcNow.Date)
            {
                throw new InvalidOperationException("Savings target date cannot be in the past.");
            }
        }

        private static SavingsGoal ToGoalDto(
            SavingsGoalEntity goal,
            IReadOnlyDictionary<string, SavingsAccountInfo> savingsAccounts)
        {
            var targets = goal.Targets
                .OrderBy(target => target.TargetDate)
                .ThenBy(target => target.Name)
                .Select(target => ToTargetDto(target, savingsAccounts))
                .ToList();

            return new SavingsGoal(
                goal.Id,
                goal.AccountNumber,
                savingsAccounts.TryGetValue(goal.AccountNumber, out var account)
                    ? account.DisplayName
                    : goal.AccountNumber,
                goal.Name,
                goal.Status,
                targets.Sum(target => target.TargetAmount),
                targets.Sum(target => target.SavedAmount),
                goal.CreatedAtUtc,
                targets);
        }

        private async Task RefreshGoalStatusesAsync(
            IReadOnlyDictionary<string, SavingsAccountInfo> savingsAccounts,
            string accountNumber,
            CancellationToken ct)
        {
            var goals = await _savingsDb.Goals
                .Include(goal => goal.Targets)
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
                var status = GetGoalStatus(goal, savingsAccounts);
                if (goal.Status == status)
                {
                    continue;
                }

                goal.Status = status;
                hasChanges = true;
            }

            if (hasChanges)
            {
                await _savingsDb.SaveChangesAsync(ct);
            }
        }

        private static string GetGoalStatus(
            SavingsGoalEntity goal,
            IReadOnlyDictionary<string, SavingsAccountInfo> savingsAccounts)
        {
            var targets = goal.Targets
                .Select(target => ToTargetDto(target, savingsAccounts))
                .ToList();

            return GetGoalStatus(targets);
        }

        private static SavingsTarget ToTargetDto(
            SavingsTargetEntity target,
            IReadOnlyDictionary<string, SavingsAccountInfo> savingsAccounts)
        {
            var accountNumber = target.AccountNumber ?? string.Empty;
            savingsAccounts.TryGetValue(accountNumber, out var account);
            var savedAmount = account?.CurrentBalance ?? 0m;

            return new SavingsTarget(
                target.Id,
                target.GoalId,
                accountNumber,
                account?.DisplayName ?? accountNumber,
                target.Name,
                target.TargetAmount,
                savedAmount,
                target.CreatedAtUtc,
                target.TargetDate);
        }

        private static string GetGoalStatus(IReadOnlyList<SavingsTarget> targets)
        {
            if (targets.Count > 0 &&
                targets.All(target => GetProgressPercentage(target) >= 100m))
            {
                return GoalMet;
            }

            if (targets.Any(target =>
                    target.TargetDate.Date < DateTime.UtcNow.Date &&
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
