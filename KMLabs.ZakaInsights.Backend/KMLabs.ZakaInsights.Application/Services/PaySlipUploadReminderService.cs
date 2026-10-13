using KMLabs.Notifications.Interfaces;
using KMLabs.Notifications.Models;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Models;
using KMLabs.ZakaInsights.Application.Security;
using KMLabs.ZakaInsights.Application.Templates.Emails;
using KMLabs.ZakaInsights.DataAccess.Auth.Context;
using KMLabs.ZakaInsights.DataAccess.Auth.Entities;
using KMLabs.ZakaInsights.DataAccess.Settings.Context;
using KMLabs.ZakaInsights.DataAccess.Settings.Entities;
using KMLabs.ZakaInsights.DTOs.Budgets;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace KMLabs.ZakaInsights.Application.Services
{
    /// <inheritdoc />
    internal sealed class PaySlipUploadReminderService : IPaySlipUploadReminderService
    {
        private readonly AuthDbContext _authDb;
        private readonly SettingsDbContext _settingsDb;
        private readonly IUserExecutionContext _userExecutionContext;
        private readonly IBudgetService _budgetService;
        private readonly ISalaryService _salaryService;
        private readonly IEmailSender _emailSender;
        private readonly IRazorComponentRenderer _razorComponentRenderer;
        private readonly PaySlipUploadReminderDefaults _defaults;
        private readonly ILogger<PaySlipUploadReminderService> _logger;

        /// <summary>
        /// Creates a new payslip and budget setup reminder service.
        /// </summary>
        /// <param name="authDb">The authentication data context.</param>
        /// <param name="settingsDb">The settings data context.</param>
        /// <param name="userExecutionContext">The scoped user execution context.</param>
        /// <param name="budgetService">The service that provides budget period information.</param>
        /// <param name="salaryService">The service that provides uploaded payslips.</param>
        /// <param name="emailSender">The email sender.</param>
        /// <param name="razorComponentRenderer">The Razor email renderer.</param>
        /// <param name="defaults">The configured fallback reminder schedule.</param>
        /// <param name="logger">The logger used for reminder diagnostics.</param>
        public PaySlipUploadReminderService(
            AuthDbContext authDb,
            SettingsDbContext settingsDb,
            IUserExecutionContext userExecutionContext,
            IBudgetService budgetService,
            ISalaryService salaryService,
            IEmailSender emailSender,
            IRazorComponentRenderer razorComponentRenderer,
            PaySlipUploadReminderDefaults defaults,
            ILogger<PaySlipUploadReminderService> logger)
        {
            _authDb = authDb;
            _settingsDb = settingsDb;
            _userExecutionContext = userExecutionContext;
            _budgetService = budgetService;
            _salaryService = salaryService;
            _emailSender = emailSender;
            _razorComponentRenderer = razorComponentRenderer;
            _defaults = defaults;
            _logger = logger;
        }

        /// <inheritdoc />
        public async Task<int> SendDueRemindersAsync(CancellationToken ct = default)
        {
            var settingsByUserId = await _settingsDb.UserSettings
                .Where(settings => settings.PaySlipUploadRemindersEnabled)
                .ToDictionaryAsync(settings => settings.UserId, StringComparer.Ordinal, ct);
            var userIds = settingsByUserId.Keys.ToList();
            var users = await _authDb.Users
                .AsNoTracking()
                .Where(user => user.EmailVerified && userIds.Contains(user.Id))
                .OrderBy(user => user.Id)
                .ToListAsync(ct);
            var sentCount = 0;

            foreach (var user in users)
            {
                ct.ThrowIfCancellationRequested();

                try
                {
                    if (await TrySendUserReminderAsync(user, settingsByUserId[user.Id], ct))
                    {
                        sentCount++;
                    }
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    _logger.LogError(
                        ex,
                        "Payslip upload reminder could not be processed for user {UserId}.",
                        user.Id);
                }
            }

            return sentCount;
        }

        private async Task<bool> TrySendUserReminderAsync(
            AuthUser user,
            UserSettings settings,
            CancellationToken ct)
        {
            using var userScope = _userExecutionContext.BeginScope(user.Id);
            var periods = (await _budgetService.GetBudgetsAsync(ct))
                .OrderBy(period => period.PeriodEndDate)
                .ToList();
            var localNow = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, _defaults.TimeZone);
            var closedPeriod = periods.LastOrDefault(period => period.PeriodEndDate.Date < localNow.Date);
            if (closedPeriod == null)
            {
                return false;
            }

            var targetMonth = AsUtcMonth(closedPeriod.Month.AddMonths(1));
            if (periods.Any(period => AsUtcMonth(period.Month) == targetMonth))
            {
                ResetReminderTracking(settings, targetMonth);
                await _settingsDb.SaveChangesAsync(ct);
                return false;
            }

            var targetPeriod = GetSalaryPeriod(targetMonth, closedPeriod.PayDay);
            var dayOfMonth = settings.PaySlipUploadReminderDayOfMonth ?? _defaults.DayOfMonth;
            var runAt = settings.PaySlipUploadReminderTime ?? _defaults.RunAt;
            var firstReminderAt = BudgetDocumentDeliverySchedule.FindOccurrence(
                closedPeriod.PeriodEndDate,
                targetPeriod.End,
                dayOfMonth,
                runAt);
            if (!firstReminderAt.HasValue)
            {
                _logger.LogInformation(
                    "Payslip reminder schedule for user {UserId} does not fall inside the missing budget period window.",
                    user.Id);
                return false;
            }

            var reminderMonthChanged = settings.PaySlipUploadReminderBudgetMonth?.Date != targetMonth.Date;
            var attempts = reminderMonthChanged ? 0 : settings.PaySlipUploadReminderSentCount;
            var maxTimes = settings.PaySlipUploadReminderMaxTimes ?? _defaults.MaxTimes;
            if (attempts >= maxTimes)
            {
                return false;
            }

            var nextReminderAt = attempts == 0 || settings.LastPaySlipUploadReminderSentAt == null
                ? firstReminderAt.Value
                : TimeZoneInfo.ConvertTimeFromUtc(
                    settings.LastPaySlipUploadReminderSentAt.Value,
                    _defaults.TimeZone).AddDays(settings.PaySlipUploadReminderFrequencyDays ?? _defaults.FrequencyDays);
            if (localNow < nextReminderAt || localNow.Date >= targetPeriod.End.Date)
            {
                return false;
            }

            var paySlipMonth = AsUtcMonth(targetMonth.AddMonths(-1));
            var paySlipUploaded = await _salaryService.GetPaySlipAsync(paySlipMonth, ct) != null;
            var body = await _razorComponentRenderer.RenderAsync<PaySlipUploadReminder>(
                new Dictionary<string, object?>
                {
                    [nameof(PaySlipUploadReminder.Name)] = user.Name,
                    [nameof(PaySlipUploadReminder.PaySlipMonth)] = paySlipMonth,
                    [nameof(PaySlipUploadReminder.BudgetMonth)] = targetMonth,
                    [nameof(PaySlipUploadReminder.PeriodStart)] = targetPeriod.Start,
                    [nameof(PaySlipUploadReminder.PeriodEnd)] = targetPeriod.End,
                    [nameof(PaySlipUploadReminder.PaySlipUploaded)] = paySlipUploaded
                });
            await _emailSender.SendAsync(
                new EmailMessage(
                    user.Email,
                    user.Name,
                    $"Set up your {targetMonth:MMMM yyyy} budget",
                    body),
                ct);

            settings.PaySlipUploadReminderBudgetMonth = targetMonth;
            settings.LastPaySlipUploadReminderSentAt = DateTime.UtcNow;
            settings.PaySlipUploadReminderSentCount = attempts + 1;
            settings.UpdatedAt = DateTime.UtcNow;
            await _settingsDb.SaveChangesAsync(ct);
            return true;
        }

        private static void ResetReminderTracking(UserSettings settings, DateTime targetMonth)
        {
            if (settings.PaySlipUploadReminderBudgetMonth?.Date != targetMonth.Date)
            {
                settings.PaySlipUploadReminderBudgetMonth = null;
                settings.LastPaySlipUploadReminderSentAt = null;
                settings.PaySlipUploadReminderSentCount = 0;
                settings.UpdatedAt = DateTime.UtcNow;
            }
        }

        private static DateTime AsUtcMonth(DateTime value)
        {
            return DateTime.SpecifyKind(new DateTime(value.Year, value.Month, 1), DateTimeKind.Utc);
        }

        private static (DateTime Start, DateTime End) GetSalaryPeriod(DateTime salaryMonth, int payDay)
        {
            var nextPayDay = DateTime.SpecifyKind(
                new DateTime(
                    salaryMonth.Year,
                    salaryMonth.Month,
                    GetClampedDay(salaryMonth.Year, salaryMonth.Month, payDay)),
                DateTimeKind.Utc);
            var end = nextPayDay.AddDays(-1);
            var previousMonth = salaryMonth.AddMonths(-1);
            var start = DateTime.SpecifyKind(
                new DateTime(
                    previousMonth.Year,
                    previousMonth.Month,
                    GetClampedDay(previousMonth.Year, previousMonth.Month, payDay)),
                DateTimeKind.Utc);

            return (start, end);
        }

        private static int GetClampedDay(int year, int month, int day)
        {
            return Math.Min(day, DateTime.DaysInMonth(year, month));
        }
    }
}
