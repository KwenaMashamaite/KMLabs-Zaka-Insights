using System.Transactions;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Security;
using KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Context;
using KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Enums;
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
        private readonly CapitecBankDbContext _capitecDb;
        private readonly DiscoveryBankDbContext _discoveryDb;
        private readonly SavingsDbContext _savingsDb;
        private readonly ICurrentUserContext _currentUser;
        private readonly ILogger<SavingsService> _logger;

        public SavingsService(
            CapitecBankDbContext capitecDb,
            DiscoveryBankDbContext discoveryDb,
            SavingsDbContext savingsDb,
            ICurrentUserContext currentUser,
            ILogger<SavingsService> logger)
        {
            _capitecDb = capitecDb;
            _discoveryDb = discoveryDb;
            _savingsDb = savingsDb;
            _currentUser = currentUser;
            _logger = logger;
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<SavingsAccountInfo>> GetSavingsAccountsAsync(CancellationToken ct = default)
        {
            _logger.LogDebug("Getting savings accounts.");

            var userId = _currentUser.UserId;

            var capitecAccounts = await _capitecDb.Accounts
                .AsNoTracking()
                .Where(account => account.UserId == userId && account.IsSavingsAccount)
                .Select(account => new SavingsAccountInfo(
                    "Capitec Bank",
                    account.AccountNumber,
                    account.AccountType.Name,
                    account.Name,
                    account.SavingsName ?? account.Name,
                    account.Statements
                        .OrderByDescending(statement => statement.ToDate)
                        .Select(statement => statement.ClosingBalance)
                        .FirstOrDefault()))
                .ToListAsync(ct);

            var discoveryAccounts = await _discoveryDb.Accounts
                .AsNoTracking()
                .Where(account => account.UserId == userId && account.AccountType == DiscoveryAccountType.SavingsAccount)
                .Select(account => new SavingsAccountInfo(
                    "Discovery Bank",
                    account.AccountNumber,
                    account.AccountType.ToString(),
                    account.Name,
                    account.SavingsName ?? account.Name,
                    account.Statements
                        .OrderByDescending(statement => statement.PeriodTo)
                        .Select(statement => statement.ClosingBalance)
                        .FirstOrDefault()))
                .ToListAsync(ct);

            return capitecAccounts
                .Concat(discoveryAccounts)
                .OrderBy(account => account.Provider)
                .ThenBy(account => account.DisplayName)
                .ToList();
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<SavingsTarget>> GetTargetsAsync(CancellationToken ct = default)
        {
            return await _savingsDb.Targets
                .AsNoTracking()
                .Where(target => target.UserId == _currentUser.UserId)
                .OrderBy(target => target.TargetDate)
                .ThenBy(target => target.Name)
                .Select(target => ToDto(target))
                .ToListAsync(ct);
        }

        /// <inheritdoc />
        public async Task<SavingsTarget> CreateTargetAsync(CreateSavingsTargetRequest request, CancellationToken ct = default)
        {
            ValidateTarget(request.Name, request.TargetAmount, request.SavedAmount, request.TargetDate);

            var target = new SavingsTargetEntity
            {
                UserId = _currentUser.UserId,
                Name = request.Name.Trim(),
                TargetAmount = request.TargetAmount,
                SavedAmount = request.SavedAmount,
                TargetDate = AsUtcDate(request.TargetDate),
                CreatedAtUtc = DateTime.UtcNow
            };

            _savingsDb.Targets.Add(target);
            await _savingsDb.SaveChangesAsync(ct);

            return ToDto(target);
        }

        /// <inheritdoc />
        public async Task<SavingsTarget> UpdateTargetAsync(
            int id,
            UpdateSavingsTargetRequest request,
            CancellationToken ct = default)
        {
            ValidateTarget(request.Name, request.TargetAmount, request.SavedAmount, request.TargetDate);

            var target = await _savingsDb.Targets
                .FirstOrDefaultAsync(target => target.Id == id && target.UserId == _currentUser.UserId, ct);

            if (target == null)
            {
                throw new InvalidOperationException("Savings target not found.");
            }

            target.Name = request.Name.Trim();
            target.TargetAmount = request.TargetAmount;
            target.SavedAmount = request.SavedAmount;
            target.TargetDate = AsUtcDate(request.TargetDate);

            await _savingsDb.SaveChangesAsync(ct);

            return ToDto(target);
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

        private static void ValidateTarget(string name, decimal targetAmount, decimal savedAmount, DateTime targetDate)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new InvalidOperationException("Savings target name is required.");
            }

            if (targetAmount <= 0m)
            {
                throw new InvalidOperationException("Savings target amount must be greater than zero.");
            }

            if (savedAmount < 0m)
            {
                throw new InvalidOperationException("Saved amount cannot be negative.");
            }

            if (savedAmount > targetAmount)
            {
                throw new InvalidOperationException("Saved amount cannot exceed the target amount.");
            }

            if (targetDate.Date < DateTime.UtcNow.Date)
            {
                throw new InvalidOperationException("Savings target date cannot be in the past.");
            }
        }

        private static SavingsTarget ToDto(SavingsTargetEntity target)
        {
            return new SavingsTarget(
                target.Id,
                target.Name,
                target.TargetAmount,
                target.SavedAmount,
                target.TargetDate);
        }

        private static DateTime AsUtcDate(DateTime value)
        {
            return DateTime.SpecifyKind(value.Date, DateTimeKind.Utc);
        }
    }
}
