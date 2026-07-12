using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Security;
using KMLabs.ZakaInsights.DataAccess.Auth.Context;
using KMLabs.ZakaInsights.DataAccess.Auth.Entities;
using KMLabs.ZakaInsights.DTOs.Settings;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.DataProtection;
using KMLabs.ZakaInsights.Application.Options;
using Microsoft.Extensions.Options;

namespace KMLabs.ZakaInsights.Application.Services
{
    /// <inheritdoc />
    internal sealed class UserSettingsService : IUserSettingsService
    {
        private readonly AuthDbContext _authDb;
        private readonly ICurrentUserContext _currentUser;
        private readonly IDataProtector _documentPasswordProtector;
        private readonly IVerificationCodeService _verificationCodeService;
        private readonly IAuthNotificationService _authNotificationService;
        private readonly AuthenticationOptions _authenticationOptions;

        /// <summary>
        /// Creates a new user settings service.
        /// </summary>
        /// <param name="authDb">The authentication data context that stores user settings.</param>
        /// <param name="currentUser">The signed-in user context.</param>
        public UserSettingsService(
            AuthDbContext authDb,
            ICurrentUserContext currentUser,
            IDataProtectionProvider dataProtectionProvider,
            IVerificationCodeService verificationCodeService,
            IAuthNotificationService authNotificationService,
            IOptions<AuthenticationOptions> authenticationOptions)
        {
            _authDb = authDb;
            _currentUser = currentUser;
            _documentPasswordProtector = dataProtectionProvider.CreateProtector(
                "KMLabs.ZakaInsights.DocumentPassword.v1");
            _verificationCodeService = verificationCodeService;
            _authNotificationService = authNotificationService;
            _authenticationOptions = authenticationOptions.Value;
        }

        /// <inheritdoc />
        public async Task<FinancialSettings> GetFinancialSettingsAsync(CancellationToken ct = default)
        {
            var settings = await _authDb.UserSettings
                .AsNoTracking()
                .FirstOrDefaultAsync(settings => settings.UserId == _currentUser.UserId, ct);

            return new FinancialSettings(
                settings?.InternalTransferMatchingEnabled ?? true,
                settings?.CrossBankTransferMatchingEnabled ?? true);
        }

        /// <inheritdoc />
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
            entity.CrossBankTransferMatchingEnabled = settings.CrossBankTransferMatchingEnabled;
            entity.UpdatedAt = DateTime.UtcNow;

            await _authDb.SaveChangesAsync(ct);

            return new FinancialSettings(
                entity.InternalTransferMatchingEnabled,
                entity.CrossBankTransferMatchingEnabled);
        }

        /// <inheritdoc />
        public async Task<bool> IsInternalTransferMatchingEnabledAsync(CancellationToken ct = default)
        {
            var settings = await GetFinancialSettingsAsync(ct);
            return settings.InternalTransferMatchingEnabled;
        }

        /// <inheritdoc />
        public async Task<bool> IsCrossBankTransferMatchingEnabledAsync(CancellationToken ct = default)
        {
            var settings = await GetFinancialSettingsAsync(ct);
            return settings.CrossBankTransferMatchingEnabled;
        }

        /// <inheritdoc />
        public async Task<DocumentPasswordStatus> GetDocumentPasswordStatusAsync(CancellationToken ct = default)
        {
            var isSet = await _authDb.UserSettings
                .AsNoTracking()
                .AnyAsync(settings => settings.UserId == _currentUser.UserId &&
                    settings.ProtectedDocumentPassword != null,
                    ct);

            return new DocumentPasswordStatus(isSet);
        }

        /// <inheritdoc />
        public async Task<DocumentPasswordStatus> UpdateDocumentPasswordAsync(
            UpdateDocumentPasswordRequest request,
            CancellationToken ct = default)
        {
            if (request.Password.Length < 8)
                throw new InvalidOperationException("The document password must contain at least 8 characters.");

            if (!string.Equals(request.Password, request.ConfirmPassword, StringComparison.Ordinal))
                throw new InvalidOperationException("The password and confirmation do not match.");

            var entity = await _authDb.UserSettings
                .FirstOrDefaultAsync(settings => settings.UserId == _currentUser.UserId, ct);
            if (entity == null)
            {
                entity = new UserSettings { UserId = _currentUser.UserId };
                _authDb.UserSettings.Add(entity);
            }

            if (entity.ProtectedDocumentPassword != null)
            {
                var currentValue = request.CurrentPasswordOrOtp?.Trim();
                var currentPasswordMatches = !string.IsNullOrEmpty(currentValue) &&
                    string.Equals(
                        _documentPasswordProtector.Unprotect(entity.ProtectedDocumentPassword),
                        currentValue,
                        StringComparison.Ordinal);
                var otpMatches = !string.IsNullOrEmpty(currentValue) &&
                    entity.DocumentPasswordResetCodeHash != null &&
                    entity.DocumentPasswordResetCodeExpiresAt >= DateTime.UtcNow &&
                    _verificationCodeService.Verify(currentValue, entity.DocumentPasswordResetCodeHash);

                if (!currentPasswordMatches && !otpMatches)
                    throw new InvalidOperationException("The current document password or one-time code is incorrect.");
            }

            entity.ProtectedDocumentPassword = _documentPasswordProtector.Protect(request.Password);
            entity.DocumentPasswordResetCodeHash = null;
            entity.DocumentPasswordResetCodeExpiresAt = null;
            entity.UpdatedAt = DateTime.UtcNow;
            await _authDb.SaveChangesAsync(ct);

            return new DocumentPasswordStatus(true);
        }

        /// <inheritdoc />
        public async Task<string?> GetDocumentPasswordAsync(CancellationToken ct = default)
        {
            var protectedPassword = await _authDb.UserSettings
                .AsNoTracking()
                .Where(settings => settings.UserId == _currentUser.UserId)
                .Select(settings => settings.ProtectedDocumentPassword)
                .FirstOrDefaultAsync(ct);

            return protectedPassword == null
                ? null
                : _documentPasswordProtector.Unprotect(protectedPassword);
        }

        /// <inheritdoc />
        public async Task RequestDocumentPasswordResetCodeAsync(CancellationToken ct = default)
        {
            var settings = await _authDb.UserSettings
                .FirstOrDefaultAsync(item => item.UserId == _currentUser.UserId, ct)
                ?? throw new InvalidOperationException("Set a document password before requesting a reset code.");
            if (settings.ProtectedDocumentPassword == null)
                throw new InvalidOperationException("Set a document password before requesting a reset code.");

            var user = await _authDb.Users
                .AsNoTracking()
                .FirstAsync(item => item.Id == _currentUser.UserId, ct);
            var code = _verificationCodeService.CreateCode();
            settings.DocumentPasswordResetCodeHash = _verificationCodeService.Hash(code);
            settings.DocumentPasswordResetCodeExpiresAt = DateTime.UtcNow.AddMinutes(
                _authenticationOptions.PasswordResetCodeMinutes);
            settings.UpdatedAt = DateTime.UtcNow;
            await _authDb.SaveChangesAsync(ct);
            await _authNotificationService.SendDocumentPasswordResetOtpAsync(
                user.Email,
                user.Name,
                code,
                _authenticationOptions.PasswordResetCodeMinutes,
                ct);
        }
    }
}
