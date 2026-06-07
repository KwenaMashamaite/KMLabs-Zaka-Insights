using System.Transactions;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Security;
using KMLabs.ZakaInsights.DataAccess.Savings.Context;
using KMLabs.ZakaInsights.DTOs.Savings;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SavingsTargetEntity = KMLabs.ZakaInsights.DataAccess.Savings.Entities.SavingsTarget;

namespace KMLabs.ZakaInsights.Application.Services
{
    /// <inheritdoc />
    public sealed class SavingsService : ISavingsService
    {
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
                .Select(target => ToDto(target, savingsAccounts))
                .ToList();
        }

        /// <inheritdoc />
        public async Task<SavingsTarget> CreateTargetAsync(CreateSavingsTargetRequest request, CancellationToken ct = default)
        {
            var savingsAccounts = await GetSavingsAccountLookupAsync(ct);
            var accountNumber = ValidateTarget(
                request.AccountNumber,
                request.Name,
                request.TargetAmount,
                request.TargetDate,
                savingsAccounts);

            var target = new SavingsTargetEntity
            {
                UserId = _currentUser.UserId,
                AccountNumber = accountNumber,
                Name = request.Name.Trim(),
                TargetAmount = request.TargetAmount,
                TargetDate = AsUtcDate(request.TargetDate),
                CreatedAtUtc = DateTime.UtcNow
            };

            _savingsDb.Targets.Add(target);
            await _savingsDb.SaveChangesAsync(ct);

            return ToDto(target, savingsAccounts);
        }

        /// <inheritdoc />
        public async Task<SavingsTarget> UpdateTargetAsync(
            int id,
            UpdateSavingsTargetRequest request,
            CancellationToken ct = default)
        {
            var savingsAccounts = await GetSavingsAccountLookupAsync(ct);
            var accountNumber = ValidateTarget(
                request.AccountNumber,
                request.Name,
                request.TargetAmount,
                request.TargetDate,
                savingsAccounts);

            var target = await _savingsDb.Targets
                .FirstOrDefaultAsync(target => target.Id == id && target.UserId == _currentUser.UserId, ct);

            if (target == null)
            {
                throw new InvalidOperationException("Savings target not found.");
            }

            target.AccountNumber = accountNumber;
            target.Name = request.Name.Trim();
            target.TargetAmount = request.TargetAmount;
            target.TargetDate = AsUtcDate(request.TargetDate);

            await _savingsDb.SaveChangesAsync(ct);

            return ToDto(target, savingsAccounts);
        }

        /// <inheritdoc />
        public async Task DeleteTargetAsync(int id, CancellationToken ct = default)
        {
            await _savingsDb.Targets
                .Where(target => target.Id == id && target.UserId == _currentUser.UserId)
                .ExecuteDeleteAsync(ct);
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
            await _savingsDb.Targets
                .Where(target => target.UserId == userId)
                .ExecuteDeleteAsync(ct);
        }

        private async Task<IReadOnlyDictionary<string, SavingsAccountInfo>> GetSavingsAccountLookupAsync(CancellationToken ct)
        {
            var accounts = await _discoveryBankService.GetSavingsAccountsAsync(ct);

            return accounts.ToDictionary(
                account => account.AccountNumber,
                StringComparer.OrdinalIgnoreCase);
        }

        private static string ValidateTarget(
            string accountNumber,
            string name,
            decimal targetAmount,
            DateTime targetDate,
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

            return cleanAccountNumber;
        }

        private static SavingsTarget ToDto(
            SavingsTargetEntity target,
            IReadOnlyDictionary<string, SavingsAccountInfo> savingsAccounts)
        {
            var accountNumber = target.AccountNumber ?? string.Empty;
            savingsAccounts.TryGetValue(accountNumber, out var account);
            var savedAmount = account?.CurrentBalance ?? 0m;

            return new SavingsTarget(
                target.Id,
                accountNumber,
                account?.DisplayName ?? accountNumber,
                target.Name,
                target.TargetAmount,
                savedAmount,
                target.TargetDate);
        }

        private static DateTime AsUtcDate(DateTime value)
        {
            return DateTime.SpecifyKind(value.Date, DateTimeKind.Utc);
        }
    }
}
