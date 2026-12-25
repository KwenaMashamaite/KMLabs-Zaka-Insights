using AutoMapper;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Models.Loans;
using KMLabs.ZakaInsights.Application.Models.Loans.CreditCards;
using KMLabs.ZakaInsights.Application.Security;
using KMLabs.ZakaInsights.DataAccess.Loans.CreditCards.Context;
using KMLabs.ZakaInsights.Contracts.Events;
using KMLabs.ZakaInsights.Domain.Providers;
using KMLabs.ZakaInsights.DTOs.Loans;
using KMLabs.ZakaInsights.DTOs.Loans.CreditCards;
using Microsoft.EntityFrameworkCore;
using CreditCardAccountEntity = KMLabs.ZakaInsights.DataAccess.Loans.CreditCards.Entities.CreditCardAccount;

namespace KMLabs.ZakaInsights.Application.Services
{
    /// <summary>
    /// Computes and exposes loan and credit positions independently from statement-import persistence.
    /// </summary>
    public sealed class LoanService :
        ILoanService,
        IIntegrationEventHandler<CreditCardStatementImportedEvent>,
        IIntegrationEventHandler<CreditCardTransactionsImportedEvent>
    {
        private const string CreditCardsCategory = "credit-cards";
        private const string CreditCardsDisplayName = "Credit cards";

        private readonly CreditCardsDbContext _db;
        private readonly ICurrentUserContext _currentUser;
        private readonly IMapper _mapper;
        private readonly ICarFinanceService? _carFinanceService;

        /// <summary>
        /// Creates a new loan service.
        /// </summary>
        /// <param name="db">The credit-card data context.</param>
        /// <param name="currentUser">The authenticated user context.</param>
        /// <param name="mapper">The mapper for credit-card persistence models.</param>
        /// <param name="carFinanceService">The optional service providing the latest imported vehicle finance positions.</param>
        public LoanService(
            CreditCardsDbContext db,
            ICurrentUserContext currentUser,
            IMapper mapper, ICarFinanceService? carFinanceService = null)
        {
            _db = db;
            _currentUser = currentUser;
            _mapper = mapper;
            _carFinanceService = carFinanceService;
        }

        /// <inheritdoc />
        public async Task<ZInLoanOverview> GetOverviewAsync(CancellationToken ct = default)
        {
            var creditCardOverview = await GetCreditCardOverviewAsync(ct);

            var categoryAmounts = new List<(string Category, string DisplayName, decimal AmountOwed)>();
            if (creditCardOverview.TotalOwed > 0m)
            {
                categoryAmounts.Add((
                    CreditCardsCategory,
                    CreditCardsDisplayName,
                    creditCardOverview.TotalOwed));
            }

            if (_carFinanceService != null)
            {
                var finance = await _carFinanceService.GetAccountsAsync(ct);
                var amountOwed = finance.Sum(account => Math.Max(0m, account.LatestStatement.OutstandingCapital));
                if (amountOwed > 0m) categoryAmounts.Add(("car-finance", "Car finance", amountOwed));
            }

            var totalDebt = categoryAmounts.Sum(item => item.AmountOwed);
            var categories = categoryAmounts
                .Select(item => new LoanCategoryBreakdownMappingSource(
                    item.Category,
                    item.DisplayName,
                    item.AmountOwed,
                    totalDebt <= 0m ? 0m : item.AmountOwed / totalDebt * 100m))
                .ToList();
            var overview = new LoanOverviewMappingSource(totalDebt, categories);

            return _mapper.Map<ZInLoanOverview>(overview);
        }

        /// <inheritdoc />
        public async Task<ZInCreditCardOverview> GetCreditCardOverviewAsync(CancellationToken ct = default)
        {
            var positions = await _db.Accounts
                .AsNoTracking()
                .Where(item => item.UserId == _currentUser.UserId)
                .OrderBy(item => item.Provider)
                .ThenBy(item => item.AccountName)
                .ToListAsync(ct);

            var cards = _mapper.Map<List<ZInCreditCard>>(positions);
            var combinedCreditLimit = cards.Sum(item => item.CreditLimit);
            var totalOwed = cards.Sum(item => item.AmountOwed);
            var availableCredit = cards.Sum(item => item.AvailableCredit);
            var overallUtilizationPercent = combinedCreditLimit <= 0m
                ? 0m
                : totalOwed / combinedCreditLimit * 100m;

            var overview = new CreditCardOverviewMappingSource(
                combinedCreditLimit,
                totalOwed,
                availableCredit,
                overallUtilizationPercent,
                cards);

            return _mapper.Map<ZInCreditCardOverview>(overview);
        }

        /// <inheritdoc />
        public async Task DeleteUserDataAsync(string userId, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                throw new ArgumentException("User identifier is required.", nameof(userId));
            }

            await _db.Accounts
                .Where(item => item.UserId == userId)
                .ExecuteDeleteAsync(ct);
            if (_carFinanceService != null) await _carFinanceService.DeleteUserDataAsync(userId, ct);
        }

        /// <inheritdoc />
        public async Task HandleAsync(
            CreditCardStatementImportedEvent integrationEvent,
            CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(integrationEvent);

            var provider = FinancialProviders.Resolve(integrationEvent.Provider)
                ?? throw new InvalidOperationException(
                    $"Credit-card computation does not support provider '{integrationEvent.Provider}'.");
            var accountNumber = Require(integrationEvent.AccountNumber, "Account number");
            var userId = Require(integrationEvent.UserId, "User identifier");
            var accountName = string.IsNullOrWhiteSpace(integrationEvent.AccountName)
                ? accountNumber
                : integrationEvent.AccountName.Trim();
            var dataThrough = AsUtcDate(integrationEvent.StatementPeriodEnd);
            var position = ComputePosition(provider.Key, integrationEvent);
            var projection = new CreditCardProjection(
                userId,
                provider.Key,
                accountNumber,
                accountName,
                position.CreditLimit,
                position.AmountOwed,
                position.AvailableCredit,
                position.UtilizationPercent,
                dataThrough,
                DateTime.UtcNow);

            var existing = await _db.Accounts
                .SingleOrDefaultAsync(item =>
                    item.UserId == userId &&
                    item.Provider == provider.Key &&
                    item.AccountNumber == accountNumber,
                    ct);

            if (existing != null && existing.DataThrough > dataThrough)
            {
                return;
            }

            if (existing == null)
            {
                existing = _mapper.Map<CreditCardAccountEntity>(projection);
                _db.Accounts.Add(existing);
            }
            else
            {
                _mapper.Map(projection, existing);
            }

            await _db.SaveChangesAsync(ct);
        }

        /// <inheritdoc />
        public async Task HandleAsync(
            CreditCardTransactionsImportedEvent integrationEvent,
            CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(integrationEvent);

            var provider = FinancialProviders.Resolve(integrationEvent.Provider)
                ?? throw new InvalidOperationException(
                    $"Credit-card computation does not support provider '{integrationEvent.Provider}'.");
            var accountNumber = Require(integrationEvent.AccountNumber, "Account number");
            var userId = Require(integrationEvent.UserId, "User identifier");
            var dataThrough = AsUtcDate(integrationEvent.DataThrough);
            var position = await _db.Accounts.SingleOrDefaultAsync(item =>
                item.UserId == userId &&
                item.Provider == provider.Key &&
                item.AccountNumber == accountNumber,
                ct);

            if (position == null)
            {
                throw new InvalidOperationException(
                    $"Credit-card position for account '{accountNumber}' was not found.");
            }

            var amountOwedChange = integrationEvent.DebitAmount - integrationEvent.CreditAmount;
            position.AmountOwed = Math.Max(position.AmountOwed + amountOwedChange, 0m);
            position.AvailableCredit = Math.Max(position.CreditLimit - position.AmountOwed, 0m);
            position.UtilizationPercent = position.CreditLimit <= 0m
                ? 0m
                : position.AmountOwed / position.CreditLimit * 100m;
            position.DataThrough = position.DataThrough >= dataThrough
                ? position.DataThrough
                : dataThrough;
            position.UpdatedAtUtc = DateTime.UtcNow;

            await _db.SaveChangesAsync(ct);
        }

        private static CreditCardPosition ComputePosition(
            string provider,
            CreditCardStatementImportedEvent integrationEvent)
        {
            decimal creditLimit;
            decimal amountOwed;

            if (provider == FinancialProviders.CapitecKey)
            {
                amountOwed = Math.Abs(integrationEvent.ClosingBalance);
                creditLimit = Math.Max((integrationEvent.AvailableBalance ?? 0m) + amountOwed, 0m);
            }
            else if (provider == FinancialProviders.DiscoveryKey)
            {
                amountOwed = Math.Max(-integrationEvent.ClosingBalance, 0m);
                creditLimit = Math.Max(integrationEvent.CreditLimit ?? 0m, 0m);
            }
            else
            {
                throw new InvalidOperationException(
                    $"Credit-card computation does not support provider '{provider}'.");
            }

            var availableCredit = Math.Max(creditLimit - amountOwed, 0m);
            var utilizationPercent = creditLimit <= 0m
                ? 0m
                : amountOwed / creditLimit * 100m;

            return new CreditCardPosition(
                creditLimit,
                amountOwed,
                availableCredit,
                utilizationPercent);
        }

        private static string Require(string? value, string fieldName)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new InvalidOperationException($"{fieldName} is required for credit-card computation.");
            }

            return value.Trim();
        }

        private static DateTime AsUtcDate(DateTime value)
        {
            return DateTime.SpecifyKind(value.Date, DateTimeKind.Utc);
        }

    }
}
