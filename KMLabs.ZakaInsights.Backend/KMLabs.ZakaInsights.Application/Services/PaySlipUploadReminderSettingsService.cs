using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Models;
using KMLabs.ZakaInsights.Application.Security;
using KMLabs.ZakaInsights.DataAccess.Settings.Context;
using KMLabs.ZakaInsights.DataAccess.Settings.Entities;
using KMLabs.ZakaInsights.DTOs.Settings;
using Microsoft.EntityFrameworkCore;

namespace KMLabs.ZakaInsights.Application.Services
{
    /// <inheritdoc />
    internal sealed class PaySlipUploadReminderSettingsService : IPaySlipUploadReminderSettingsService
    {
        private readonly SettingsDbContext _settingsDb;
        private readonly ICurrentUserContext _currentUser;
        private readonly PaySlipUploadReminderDefaults _defaults;

        /// <summary>
        /// Creates a service that manages user-specific payslip and budget setup reminder settings.
        /// </summary>
        /// <param name="settingsDb">The data context that stores user settings.</param>
        /// <param name="currentUser">The signed-in user context.</param>
        /// <param name="defaults">The configured fallback reminder schedule.</param>
        public PaySlipUploadReminderSettingsService(
            SettingsDbContext settingsDb,
            ICurrentUserContext currentUser,
            PaySlipUploadReminderDefaults defaults)
        {
            _settingsDb = settingsDb;
            _currentUser = currentUser;
            _defaults = defaults;
        }

        /// <inheritdoc />
        public async Task<PaySlipUploadReminderSettings> GetAsync(CancellationToken ct = default)
        {
            var settings = await _settingsDb.UserSettings
                .AsNoTracking()
                .FirstOrDefaultAsync(item => item.UserId == _currentUser.UserId, ct);
            return ToDto(settings);
        }

        /// <inheritdoc />
        public async Task<PaySlipUploadReminderSettings> UpdateAsync(
            UpdatePaySlipUploadReminderSettings request,
            CancellationToken ct = default)
        {
            var entity = await _settingsDb.UserSettings
                .FirstOrDefaultAsync(item => item.UserId == _currentUser.UserId, ct);
            if (entity == null)
            {
                entity = new UserSettings { UserId = _currentUser.UserId };
                _settingsDb.UserSettings.Add(entity);
            }

            if (!request.Enabled)
            {
                entity.PaySlipUploadRemindersEnabled = false;
                entity.PaySlipUploadReminderDayOfMonth = null;
                entity.PaySlipUploadReminderTime = null;
                entity.PaySlipUploadReminderFrequencyDays = null;
                entity.PaySlipUploadReminderMaxTimes = null;
                entity.PaySlipUploadReminderBudgetMonth = null;
                entity.LastPaySlipUploadReminderSentAt = null;
                entity.PaySlipUploadReminderSentCount = 0;
                entity.UpdatedAt = DateTime.UtcNow;
                await _settingsDb.SaveChangesAsync(ct);
                return ToDto(entity);
            }

            var dayOfMonth = request.DayOfMonth
                ?? throw new InvalidOperationException("Select a reminder date.");
            var runAt = request.RunAt
                ?? throw new InvalidOperationException("Select a reminder time.");
            var frequencyDays = request.FrequencyDays
                ?? throw new InvalidOperationException("Select a reminder frequency.");
            var maxTimes = request.MaxTimes
                ?? throw new InvalidOperationException("Select the maximum number of reminders.");

            if (dayOfMonth is < 1 or > 31)
                throw new InvalidOperationException("Select a reminder date between day 1 and day 31.");
            if (frequencyDays < 1)
                throw new InvalidOperationException("Reminder frequency must be at least 1 day.");
            if (maxTimes < 1)
                throw new InvalidOperationException("Maximum reminders must be at least 1.");

            entity.PaySlipUploadRemindersEnabled = true;
            entity.PaySlipUploadReminderDayOfMonth = dayOfMonth;
            entity.PaySlipUploadReminderTime = runAt;
            entity.PaySlipUploadReminderFrequencyDays = frequencyDays;
            entity.PaySlipUploadReminderMaxTimes = maxTimes;
            entity.UpdatedAt = DateTime.UtcNow;
            await _settingsDb.SaveChangesAsync(ct);
            return ToDto(entity);
        }

        private PaySlipUploadReminderSettings ToDto(UserSettings? settings)
        {
            return new PaySlipUploadReminderSettings(
                settings?.PaySlipUploadRemindersEnabled ?? false,
                settings?.PaySlipUploadReminderDayOfMonth ?? _defaults.DayOfMonth,
                settings?.PaySlipUploadReminderTime ?? _defaults.RunAt,
                settings?.PaySlipUploadReminderFrequencyDays ?? _defaults.FrequencyDays,
                settings?.PaySlipUploadReminderMaxTimes ?? _defaults.MaxTimes,
                _defaults.DayOfMonth,
                _defaults.RunAt,
                _defaults.FrequencyDays,
                _defaults.MaxTimes,
                _defaults.TimeZone.Id);
        }
    }
}
