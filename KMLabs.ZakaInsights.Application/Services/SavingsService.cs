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

            if (request.TargetAmount <= 0m)
            {
                throw new InvalidOperationException("Savings goal amount must be greater than zero.");
            }

            if (request.TargetDate.Date < DateTime.UtcNow.Date)
            {
                throw new InvalidOperationException("Savings goal date cannot be in the past.");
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
                TargetAmount = request.TargetAmount,
                OpeningBalance = savingsAccounts[accountNumber].CurrentBalance,
                TargetDate = AsUtcDate(request.TargetDate),
                CreatedAtUtc = DateTime.UtcNow
            };

            _savingsDb.Goals.Add(goal);
            await _savingsDb.SaveChangesAsync(ct);

            return ToGoalDto(goal, savingsAccounts);
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<SavingsTarget>> GetTargetsAsync(CancellationToken ct = default)
        {
            var goals = await _savingsDb.Goals
                .AsNoTracking()
                .Include(goal => goal.Targets)
                .Where(goal => goal.UserId == _currentUser.UserId)
                .ToListAsync(ct);

            var savingsAccounts = await GetSavingsAccountLookupAsync(ct);

            return goals
                .SelectMany(goal => ToTargetDtos(goal, savingsAccounts))
                .OrderBy(target => target.TargetDate)
                .ThenBy(target => target.Name)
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
                request.TargetDate,
                activeGoal);

            var target = new SavingsTargetEntity
            {
                GoalId = activeGoal.Id,
                Goal = activeGoal,
                UserId = _currentUser.UserId,
                AccountNumber = accountNumber,
                Name = request.Name.Trim(),
                TargetAmount = request.TargetAmount,
                TargetDate = AsUtcDate(request.TargetDate),
                CreatedAtUtc = DateTime.UtcNow
            };

            activeGoal.Targets.Add(target);
            _savingsDb.Targets.Add(target);
            await _savingsDb.SaveChangesAsync(ct);
            await RefreshGoalStatusesAsync(savingsAccounts, accountNumber, ct);

            return ToTargetDtos(activeGoal, savingsAccounts)
                .First(savedTarget => savedTarget.Id == target.Id);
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
                request.TargetDate,
                target.Goal,
                target.Id);

            target.AccountNumber = accountNumber;
            target.Name = request.Name.Trim();
            target.TargetAmount = request.TargetAmount;
            target.TargetDate = AsUtcDate(request.TargetDate);

            await _savingsDb.SaveChangesAsync(ct);
            await RefreshGoalStatusesAsync(savingsAccounts, accountNumber, ct);

            return ToTargetDtos(target.Goal, savingsAccounts)
                .First(savedTarget => savedTarget.Id == target.Id);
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
            DateTime targetDate,
            SavingsGoalEntity goal,
            int? existingTargetId = null)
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

            if (targetDate.Date > goal.TargetDate.Date)
            {
                throw new InvalidOperationException("Savings target date cannot be after the goal date.");
            }

            var otherTargetsAmount = goal.Targets
                .Where(target => !existingTargetId.HasValue || target.Id != existingTargetId.Value)
                .Sum(target => target.TargetAmount);

            if (otherTargetsAmount + targetAmount > goal.TargetAmount)
            {
                throw new InvalidOperationException("Savings targets cannot exceed the goal amount.");
            }
        }

        private static SavingsGoal ToGoalDto(
            SavingsGoalEntity goal,
            IReadOnlyDictionary<string, SavingsAccountInfo> savingsAccounts)
        {
            var targets = ToTargetDtos(goal, savingsAccounts);
            var savedAmount = GetGoalSavedAmount(goal, savingsAccounts);

            return new SavingsGoal(
                goal.Id,
                goal.AccountNumber,
                savingsAccounts.TryGetValue(goal.AccountNumber, out var account)
                    ? account.DisplayName
                    : goal.AccountNumber,
                goal.Name,
                goal.Status,
                goal.TargetAmount,
                savedAmount,
                goal.OpeningBalance,
                goal.ClosingBalance,
                goal.CreatedAtUtc,
                goal.TargetDate,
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
            var savedAmount = GetGoalSavedAmount(goal, savingsAccounts);

            if (goal.TargetDate.Date > DateTime.UtcNow.Date)
            {
                return GoalInProgress;
            }

            if (goal.TargetAmount > 0m && savedAmount >= goal.TargetAmount)
            {
                return GoalMet;
            }

            return GoalFailed;
        }

        private static List<SavingsTarget> ToTargetDtos(
            SavingsGoalEntity goal,
            IReadOnlyDictionary<string, SavingsAccountInfo> savingsAccounts)
        {
            var remainingSavedAmount = Math.Max(0m, GetGoalSavedAmount(goal, savingsAccounts));
            var targets = new List<SavingsTarget>();

            foreach (var target in GetOrderedTargets(goal))
            {
                var targetSavedAmount = Math.Min(target.TargetAmount, remainingSavedAmount);
                remainingSavedAmount -= targetSavedAmount;
                targets.Add(ToTargetDto(target, savingsAccounts, targetSavedAmount));
            }

            return targets;
        }

        private static SavingsTarget ToTargetDto(
            SavingsTargetEntity target,
            IReadOnlyDictionary<string, SavingsAccountInfo> savingsAccounts,
            decimal savedAmount)
        {
            var accountNumber = target.AccountNumber ?? string.Empty;
            savingsAccounts.TryGetValue(accountNumber, out var account);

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

        private static IEnumerable<SavingsTargetEntity> GetOrderedTargets(SavingsGoalEntity goal)
        {
            return goal.Targets
                .OrderBy(target => target.TargetDate)
                .ThenBy(target => target.CreatedAtUtc)
                .ThenBy(target => target.Name);
        }

        private static decimal GetGoalSavedAmount(
            SavingsGoalEntity goal,
            IReadOnlyDictionary<string, SavingsAccountInfo> savingsAccounts)
        {
            if (!savingsAccounts.TryGetValue(goal.AccountNumber, out var account))
            {
                return 0m;
            }

            var balance = goal.ClosingBalance ?? account.CurrentBalance;

            return balance - goal.OpeningBalance;
        }

        private static bool CaptureClosingBalance(
            SavingsGoalEntity goal,
            IReadOnlyDictionary<string, SavingsAccountInfo> savingsAccounts)
        {
            if (goal.ClosingBalance.HasValue ||
                goal.TargetDate.Date > DateTime.UtcNow.Date)
            {
                return false;
            }

            goal.ClosingBalance = savingsAccounts.TryGetValue(goal.AccountNumber, out var account)
                ? account.CurrentBalance
                : 0m;

            return true;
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
