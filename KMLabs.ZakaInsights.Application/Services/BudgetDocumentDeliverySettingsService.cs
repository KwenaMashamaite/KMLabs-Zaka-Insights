using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Models;
using KMLabs.ZakaInsights.Application.Security;
using KMLabs.ZakaInsights.DataAccess.Auth.Context;
using KMLabs.ZakaInsights.DataAccess.Auth.Entities;
using KMLabs.ZakaInsights.DTOs.Settings;
using KMLabs.ZakaInsights.DTOs.Features;
using Microsoft.EntityFrameworkCore;

namespace KMLabs.ZakaInsights.Application.Services
{
    /// <summary>
    /// Validates and persists the signed-in user's automated budget report delivery preference.
    /// </summary>
    internal sealed class BudgetDocumentDeliverySettingsService : IBudgetDocumentDeliverySettingsService
    {
        private readonly AuthDbContext _authDb;
        private readonly IBudgetService _budgetService;
        private readonly ICurrentUserContext _currentUser;
        private readonly BudgetDocumentDeliveryDefaults _defaults;
        private readonly IFeatureAvailabilityService _featureAvailability;

        /// <summary>
        /// Creates a service that manages user-specific automated budget report delivery settings.
        /// </summary>
        /// <param name="authDb">The authentication data context that stores user settings.</param>
        /// <param name="budgetService">The service that provides budget-period boundaries for validation.</param>
        /// <param name="currentUser">The signed-in user context.</param>
        /// <param name="defaults">The application-configured fallback delivery schedule.</param>
        /// <param name="featureAvailability">The service that controls optional report capabilities.</param>
        public BudgetDocumentDeliverySettingsService(
            AuthDbContext authDb,
            IBudgetService budgetService,
            ICurrentUserContext currentUser,
            BudgetDocumentDeliveryDefaults defaults,
            IFeatureAvailabilityService featureAvailability)
        {
            _authDb = authDb;
            _budgetService = budgetService;
            _currentUser = currentUser;
            _defaults = defaults;
            _featureAvailability = featureAvailability;
        }

        /// <summary>
        /// Gets the effective automated report delivery schedule for the signed-in user.
        /// </summary>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The user's override or the application-configured default schedule.</returns>
        public async Task<BudgetDocumentDeliverySettings> GetAsync(CancellationToken ct = default)
        {
            var settings = await _authDb.UserSettings
                .AsNoTracking()
                .FirstOrDefaultAsync(item => item.UserId == _currentUser.UserId, ct);
            return ToDto(settings);
        }

        /// <summary>
        /// Validates and saves an automated report delivery preference for the signed-in user.
        /// </summary>
        /// <param name="request">The default-selection or user-specific schedule to save.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The effective saved report delivery schedule.</returns>
        public async Task<BudgetDocumentDeliverySettings> UpdateAsync(
            UpdateBudgetDocumentDeliverySettings request,
            CancellationToken ct = default)
        {
            if (!Enum.IsDefined(request.ReportSelection))
            {
                throw new InvalidOperationException("Select a valid budget report type.");
            }

            if (request.ReportSelection != BudgetDocumentDeliveryReportSelection.Standard &&
                !await _featureAvailability.IsEnabledAsync(FeatureNames.AdvancedBudgetReports, ct))
            {
                throw new InvalidOperationException("Advanced budget reports are not currently available.");
            }

            int? dayOfMonth = null;
            TimeOnly? runAt = null;

            if (!request.UsesDefaultSchedule)
            {
                dayOfMonth = request.DayOfMonth
                    ?? throw new InvalidOperationException("Select a delivery date.");
                runAt = request.RunAt
                    ?? throw new InvalidOperationException("Select a delivery time.");
                if (dayOfMonth is < 1 or > 31)
                {
                    throw new InvalidOperationException("Select a delivery date between day 1 and day 31.");
                }

                await ValidateWindowAsync(dayOfMonth.Value, runAt.Value, ct);
            }

            var entity = await _authDb.UserSettings
                .FirstOrDefaultAsync(item => item.UserId == _currentUser.UserId, ct);
            if (entity == null)
            {
                entity = new UserSettings { UserId = _currentUser.UserId };
                _authDb.UserSettings.Add(entity);
            }

            var scheduleChanged =
                entity.BudgetDocumentDeliveryDayOfMonth != dayOfMonth ||
                entity.BudgetDocumentDeliveryTime != runAt;
            var effectiveDayOfMonth = dayOfMonth ?? _defaults.DayOfMonth;
            var effectiveRunAt = runAt ?? _defaults.RunAt;
            var currentReportWillBeResent = scheduleChanged &&
                await WillResendCurrentReportAsync(
                    entity.LastBudgetDocumentDeliveredPeriodEnd,
                    effectiveDayOfMonth,
                    effectiveRunAt,
                    ct);

            entity.BudgetDocumentDeliveryDayOfMonth = dayOfMonth;
            entity.BudgetDocumentDeliveryTime = runAt;
            entity.BudgetDocumentDeliveryReportSelection = (int)request.ReportSelection;
            if (currentReportWillBeResent)
            {
                entity.LastBudgetDocumentDeliveredPeriodEnd = null;
            }

            entity.UpdatedAt = DateTime.UtcNow;
            await _authDb.SaveChangesAsync(ct);
            return ToDto(entity, currentReportWillBeResent);
        }

        private async Task<bool> WillResendCurrentReportAsync(
            DateTime? lastDeliveredPeriodEnd,
            int dayOfMonth,
            TimeOnly runAt,
            CancellationToken ct)
        {
            if (!lastDeliveredPeriodEnd.HasValue)
            {
                return false;
            }

            var periods = (await _budgetService.GetSalariesAsync(ct))
                .OrderBy(item => item.PeriodEndDate)
                .ToList();
            if (periods.Count < 2)
            {
                return false;
            }

            var closedPeriod = periods[^2];
            var nextPeriod = periods[^1];
            if (lastDeliveredPeriodEnd.Value.Date != closedPeriod.PeriodEndDate.Date)
            {
                return false;
            }

            var deliveryAt = BudgetDocumentDeliverySchedule.FindOccurrence(
                closedPeriod.PeriodEndDate,
                nextPeriod.PeriodEndDate,
                dayOfMonth,
                runAt);
            var localNow = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, _defaults.TimeZone);
            return deliveryAt.HasValue && deliveryAt.Value > localNow;
        }

        private async Task ValidateWindowAsync(int dayOfMonth, TimeOnly runAt, CancellationToken ct)
        {
            var periods = (await _budgetService.GetSalariesAsync(ct))
                .OrderBy(item => item.PeriodEndDate)
                .ToList();
            if (periods.Count < 2)
                throw new InvalidOperationException("Create the next budget period before setting a custom delivery schedule.");

            var closedPeriod = periods[^2];
            var nextPeriod = periods[^1];
            if (BudgetDocumentDeliverySchedule.FindOccurrence(
                    closedPeriod.PeriodEndDate,
                    nextPeriod.PeriodEndDate,
                    dayOfMonth,
                    runAt) == null)
            {
                throw new InvalidOperationException(
                    $"Choose a date after {closedPeriod.PeriodEndDate:dd MMMM} and before {nextPeriod.PeriodEndDate:dd MMMM}.");
            }
        }

        private BudgetDocumentDeliverySettings ToDto(
            UserSettings? settings,
            bool currentReportWillBeResent = false)
        {
            var usesDefault = settings?.BudgetDocumentDeliveryDayOfMonth is null;
            var reportSelection = settings != null &&
                Enum.IsDefined(typeof(BudgetDocumentDeliveryReportSelection), settings.BudgetDocumentDeliveryReportSelection)
                    ? (BudgetDocumentDeliveryReportSelection)settings.BudgetDocumentDeliveryReportSelection
                    : BudgetDocumentDeliveryReportSelection.Standard;
            return new BudgetDocumentDeliverySettings(
                usesDefault,
                settings?.BudgetDocumentDeliveryDayOfMonth ?? _defaults.DayOfMonth,
                settings?.BudgetDocumentDeliveryTime ?? _defaults.RunAt,
                _defaults.DayOfMonth,
                _defaults.RunAt,
                _defaults.TimeZone.Id,
                reportSelection,
                currentReportWillBeResent);
        }
    }
}
