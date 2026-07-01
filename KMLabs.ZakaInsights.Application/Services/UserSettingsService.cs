using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Security;
using KMLabs.ZakaInsights.DataAccess.Auth.Context;
using KMLabs.ZakaInsights.DataAccess.Auth.Entities;
using KMLabs.ZakaInsights.DTOs.Settings;
using Microsoft.EntityFrameworkCore;

namespace KMLabs.ZakaInsights.Application.Services
{
    internal sealed class UserSettingsService : IUserSettingsService
    {
        private readonly AuthDbContext _authDb;
        private readonly ICurrentUserContext _currentUser;

        public UserSettingsService(
            AuthDbContext authDb,
            ICurrentUserContext currentUser)
        {
            _authDb = authDb;
            _currentUser = currentUser;
        }

        public async Task<FinancialSettings> GetFinancialSettingsAsync(CancellationToken ct = default)
        {
            var settings = await _authDb.UserSettings
                .AsNoTracking()
                .FirstOrDefaultAsync(settings => settings.UserId == _currentUser.UserId, ct);

            return new FinancialSettings(
                settings?.InternalTransferMatchingEnabled ?? true);
        }

        public async Task<FinancialSettings> UpdateFinancialSettingsAsync(
            FinancialSettings settings,
            CancellationToken ct = default)
        {
            var entity = await _authDb.UserSettings
                .FirstOrDefaultAsync(settings => settings.UserId == _currentUser.UserId, ct);

            if (entity == null)
            {
                entity = new UserSettings
                {
                    UserId = _currentUser.UserId
                };
                _authDb.UserSettings.Add(entity);
            }

            entity.InternalTransferMatchingEnabled = settings.InternalTransferMatchingEnabled;
            entity.UpdatedAt = DateTime.UtcNow;

            await _authDb.SaveChangesAsync(ct);

            return new FinancialSettings(entity.InternalTransferMatchingEnabled);
        }

        public async Task<bool> IsInternalTransferMatchingEnabledAsync(CancellationToken ct = default)
        {
            var settings = await GetFinancialSettingsAsync(ct);
            return settings.InternalTransferMatchingEnabled;
        }
    }
}
