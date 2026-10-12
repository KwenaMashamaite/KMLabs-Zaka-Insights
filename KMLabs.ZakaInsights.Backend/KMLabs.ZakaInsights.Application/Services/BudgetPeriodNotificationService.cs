using KMLabs.Notifications.Interfaces;
using KMLabs.Notifications.Models;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Models.Budgets;
using KMLabs.ZakaInsights.Application.Templates.Emails;
using KMLabs.ZakaInsights.DataAccess.Auth.Context;
using KMLabs.ZakaInsights.DataAccess.Settings.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace KMLabs.ZakaInsights.Application.Services
{
    /// <inheritdoc />
    public sealed class BudgetPeriodNotificationService : IBudgetPeriodNotificationService
    {
        private readonly AuthDbContext _authDb;
        private readonly SettingsDbContext _settingsDb;
        private readonly IEmailSender _emailSender;
        private readonly IRazorComponentRenderer _razorComponentRenderer;
        private readonly ILogger<BudgetPeriodNotificationService> _logger;

        /// <summary>
        /// Creates a new budget period notification service.
        /// </summary>
        /// <param name="authDb">The authentication data context.</param>
        /// <param name="settingsDb">The settings data context.</param>
        /// <param name="emailSender">The email sender.</param>
        /// <param name="razorComponentRenderer">The Razor template renderer.</param>
        /// <param name="logger">The logger used for notification diagnostics.</param>
        public BudgetPeriodNotificationService(
            AuthDbContext authDb,
            SettingsDbContext settingsDb,
            IEmailSender emailSender,
            IRazorComponentRenderer razorComponentRenderer,
            ILogger<BudgetPeriodNotificationService> logger)
        {
            _authDb = authDb;
            _settingsDb = settingsDb;
            _emailSender = emailSender;
            _razorComponentRenderer = razorComponentRenderer;
            _logger = logger;
        }

        /// <inheritdoc />
        public async Task NotifyBudgetPeriodsCreatedAsync(
            IReadOnlyList<CreatedBudgetPeriod> createdPeriods,
            CancellationToken ct = default)
        {
            if (createdPeriods.Count == 0)
            {
                return;
            }

            var userIds = createdPeriods
                .Select(period => period.UserId)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            var usersById = await _authDb.Users
                .AsNoTracking()
                .Where(user => userIds.Contains(user.Id))
                .ToDictionaryAsync(user => user.Id, StringComparer.OrdinalIgnoreCase, ct);
            var disabledUserIds = await _settingsDb.UserSettings
                .AsNoTracking()
                .Where(settings =>
                    userIds.Contains(settings.UserId) &&
                    !settings.BudgetPeriodUpdatesEnabled)
                .Select(settings => settings.UserId)
                .ToHashSetAsync(StringComparer.OrdinalIgnoreCase, ct);

            foreach (var period in createdPeriods)
            {
                if (!usersById.TryGetValue(period.UserId, out var user))
                {
                    _logger.LogWarning(
                        "Budget period was created for user {UserId}, but the user account was not found for notification.",
                        period.UserId);
                    continue;
                }

                if (disabledUserIds.Contains(user.Id))
                {
                    _logger.LogInformation(
                        "Skipped budget period notification for user {UserId} because the notification type is disabled.",
                        user.Id);
                    continue;
                }

                var body = await _razorComponentRenderer.RenderAsync<BudgetPeriodCreated>(new Dictionary<string, object?>
                {
                    [nameof(BudgetPeriodCreated.Name)] = user.Name,
                    [nameof(BudgetPeriodCreated.FromDate)] = period.FromDate,
                    [nameof(BudgetPeriodCreated.ToDate)] = period.ToDate,
                    [nameof(BudgetPeriodCreated.BudgetCount)] = period.BudgetCount
                });
                var message = new EmailMessage(
                    user.Email,
                    user.Name,
                    "Your budget period is ready",
                    body);

                await _emailSender.SendAsync(message, ct);
            }
        }
    }
}
