using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Security;
using KMLabs.ZakaInsights.DataAccess.Auth.Context;
using KMLabs.ZakaInsights.DataAccess.Settings.Context;
using KMLabs.ZakaInsights.DataAccess.Settings.Entities;
using KMLabs.ZakaInsights.DTOs.Settings;
using KMLabs.ZakaInsights.Domain.Settings;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.DataProtection;
using KMLabs.ZakaInsights.Application.Options;
using Microsoft.Extensions.Options;

namespace KMLabs.ZakaInsights.Application.Services
{
    /// <inheritdoc />
    internal sealed class UserSettingsService : IUserSettingsService
    {
        private const int FinancialChatProviderSettingId = 1;

        private readonly AuthDbContext _authDb;
        private readonly SettingsDbContext _settingsDb;
        private readonly ICurrentUserContext _currentUser;
        private readonly IDataProtector _documentPasswordProtector;
        private readonly IVerificationCodeService _verificationCodeService;
        private readonly IAuthNotificationService _authNotificationService;
        private readonly IStoredDocumentPasswordRotationService _documentPasswordRotationService;
        private readonly AuthenticationOptions _authenticationOptions;

        /// <summary>
        /// Creates a new user settings service.
        /// </summary>
        /// <param name="authDb">The authentication data context used to resolve account contact details.</param>
        /// <param name="settingsDb">The settings data context that stores user preferences.</param>
        /// <param name="currentUser">The signed-in user context.</param>
        /// <param name="dataProtectionProvider">The provider used to protect the recoverable document password.</param>
        /// <param name="verificationCodeService">The service that validates document-password reset codes.</param>
        /// <param name="authNotificationService">The service that sends document-password reset codes.</param>
        /// <param name="documentPasswordRotationService">The service that reprotects retained uploads after a password change.</param>
        /// <param name="authenticationOptions">The authentication and reset-code settings.</param>
        public UserSettingsService(
            AuthDbContext authDb,
            SettingsDbContext settingsDb,
            ICurrentUserContext currentUser,
            IDataProtectionProvider dataProtectionProvider,
            IVerificationCodeService verificationCodeService,
            IAuthNotificationService authNotificationService,
            IStoredDocumentPasswordRotationService documentPasswordRotationService,
            IOptions<AuthenticationOptions> authenticationOptions)
        {
            _authDb = authDb;
            _settingsDb = settingsDb;
            _currentUser = currentUser;
            _documentPasswordProtector = dataProtectionProvider.CreateProtector(
                "KMLabs.ZakaInsights.DocumentPassword.v1");
            _verificationCodeService = verificationCodeService;
            _authNotificationService = authNotificationService;
            _documentPasswordRotationService = documentPasswordRotationService;
            _authenticationOptions = authenticationOptions.Value;
        }

        /// <inheritdoc />
        public async Task<FinancialSettings> GetFinancialSettingsAsync(CancellationToken ct = default)
        {
            var settings = await _settingsDb.UserSettings
                .AsNoTracking()
                .FirstOrDefaultAsync(settings => settings.UserId == _currentUser.UserId, ct);

            return new FinancialSettings(
                settings?.InternalTransferMatchingEnabled ?? true,
                settings?.CrossBankTransferMatchingEnabled ?? true,
                ToSpendingAnalysisPeriod(settings?.SpendingAnalysisPeriod),
                ToBudgetReportContentSettings(settings),
                ToSavingsContributionPeriod(settings?.SavingsContributionPeriod),
                settings?.UnprocessedTransactionsEnabled ?? true,
                settings?.InterimBudgetReportsEnabled ?? false);
        }

        /// <inheritdoc />
        public async Task<FinancialSettings> UpdateFinancialSettingsAsync(
            FinancialSettings settings,
            CancellationToken ct = default)
        {
            var reportContent = settings.ReportContent ?? new BudgetReportContentSettings();

            if (!Enum.IsDefined(settings.SpendingAnalysisPeriod))
            {
                throw new InvalidOperationException("Select a valid spending analysis period.");
            }

            if (!Enum.IsDefined(settings.SavingsContributionPeriod))
            {
                throw new InvalidOperationException("Select a valid savings contribution period.");
            }

            if (!reportContent.IncludeBudgets)
            {
                throw new InvalidOperationException("Budgets must be included in generated reports.");
            }

            var entity = await _settingsDb.UserSettings
                .FirstOrDefaultAsync(settings => settings.UserId == _currentUser.UserId, ct);

            if (entity == null)
            {
                entity = new UserSettings
                {
                    UserId = _currentUser.UserId
                };
                _settingsDb.UserSettings.Add(entity);
            }

            entity.InternalTransferMatchingEnabled = settings.InternalTransferMatchingEnabled;
            entity.CrossBankTransferMatchingEnabled = settings.CrossBankTransferMatchingEnabled;
            entity.UnprocessedTransactionsEnabled = settings.UnprocessedTransactionsEnabled;
            entity.SpendingAnalysisPeriod = settings.SpendingAnalysisPeriod;
            entity.SavingsContributionPeriod = settings.SavingsContributionPeriod;
            entity.BudgetReportIncomeBreakdownEnabled = reportContent.IncludeIncomeBreakdown;
            entity.BudgetReportTransactionsBreakdownEnabled = reportContent.IncludeTransactionsBreakdown;
            entity.BudgetReportSavingsBreakdownEnabled = reportContent.IncludeSavingsBreakdown;
            entity.BudgetReportAiInsightsEnabled = reportContent.IncludeAiInsights;
            entity.BudgetReportBenefitsEnabled = reportContent.IncludeBenefits;
            entity.InterimBudgetReportsEnabled = settings.InterimBudgetReportsEnabled;
            entity.UpdatedAt = DateTime.UtcNow;

            await _settingsDb.SaveChangesAsync(ct);

            return new FinancialSettings(
                entity.InternalTransferMatchingEnabled,
                entity.CrossBankTransferMatchingEnabled,
                entity.SpendingAnalysisPeriod,
                ToBudgetReportContentSettings(entity),
                entity.SavingsContributionPeriod,
                entity.UnprocessedTransactionsEnabled,
                entity.InterimBudgetReportsEnabled);
        }

        /// <inheritdoc />
        public async Task<NotificationSettings> GetNotificationSettingsAsync(CancellationToken ct = default)
        {
            var settings = await _settingsDb.UserSettings
                .AsNoTracking()
                .FirstOrDefaultAsync(item => item.UserId == _currentUser.UserId, ct);

            return settings == null
                ? new NotificationSettings(false, true, true, true)
                : ToNotificationSettings(settings);
        }

        /// <inheritdoc />
        public async Task<NotificationSettings> UpdateNotificationSettingsAsync(
            UpdateNotificationSettingsRequest request,
            CancellationToken ct = default)
        {
            var entity = await _settingsDb.UserSettings
                .FirstOrDefaultAsync(item => item.UserId == _currentUser.UserId, ct);
            if (entity == null)
            {
                entity = new UserSettings { UserId = _currentUser.UserId };
                _settingsDb.UserSettings.Add(entity);
            }

            entity.PaySlipUploadRemindersEnabled = request.PaySlipUploadRemindersEnabled;
            entity.BudgetPeriodUpdatesEnabled = request.BudgetPeriodUpdatesEnabled;
            entity.BudgetFinalizationUpdatesEnabled = request.BudgetFinalizationUpdatesEnabled;
            entity.GeneratedReportEmailsEnabled = request.GeneratedReportEmailsEnabled;
            entity.UpdatedAt = DateTime.UtcNow;
            await _settingsDb.SaveChangesAsync(ct);

            return ToNotificationSettings(entity);
        }

        /// <inheritdoc />
        public async Task<string?> GetFinancialToolPermissionPreferencesAsync(CancellationToken ct = default)
        {
            var userId = _currentUser.UserId;
            return await _settingsDb.UserSettings.AsNoTracking()
                .Where(settings => settings.UserId == userId)
                .Select(settings => settings.FinancialToolPermissionPreferences)
                .FirstOrDefaultAsync(ct);
        }

        /// <inheritdoc />
        public async Task UpdateFinancialToolPermissionPreferencesAsync(string scopes, CancellationToken ct = default)
        {
            var userId = _currentUser.UserId;
            var entity = await _settingsDb.UserSettings.FirstOrDefaultAsync(settings => settings.UserId == userId, ct);
            if (entity is null)
            {
                entity = new UserSettings { UserId = userId };
                _settingsDb.UserSettings.Add(entity);
            }

            entity.FinancialToolPermissionPreferences = scopes;
            entity.UpdatedAt = DateTime.UtcNow;
            await _settingsDb.SaveChangesAsync(ct);
        }

        /// <inheritdoc />
        public async Task<bool> IsFinancialChatAutoWriteApprovalEnabledAsync(CancellationToken ct = default)
        {
            var userId = _currentUser.UserId;
            return await _settingsDb.UserSettings.AsNoTracking()
                .Where(settings => settings.UserId == userId)
                .Select(settings => settings.FinancialChatAutoWriteApproval)
                .FirstOrDefaultAsync(ct);
        }

        /// <inheritdoc />
        public async Task UpdateFinancialChatAutoWriteApprovalAsync(bool enabled, CancellationToken ct = default)
        {
            var userId = _currentUser.UserId;
            var entity = await _settingsDb.UserSettings.FirstOrDefaultAsync(settings => settings.UserId == userId, ct);
            if (entity is null)
            {
                entity = new UserSettings { UserId = userId };
                _settingsDb.UserSettings.Add(entity);
            }

            entity.FinancialChatAutoWriteApproval = enabled;
            entity.UpdatedAt = DateTime.UtcNow;
            await _settingsDb.SaveChangesAsync(ct);
        }

        /// <inheritdoc />
        public async Task<bool> IsFinancialChatBulkDecisionsEnabledAsync(CancellationToken ct = default)
        {
            var userId = _currentUser.UserId;
            return await _settingsDb.UserSettings.AsNoTracking()
                .Where(settings => settings.UserId == userId)
                .Select(settings => settings.FinancialChatBulkDecisions)
                .FirstOrDefaultAsync(ct);
        }

        /// <inheritdoc />
        public async Task UpdateFinancialChatBulkDecisionsAsync(bool enabled, CancellationToken ct = default)
        {
            var userId = _currentUser.UserId;
            var entity = await _settingsDb.UserSettings.FirstOrDefaultAsync(settings => settings.UserId == userId, ct);
            if (entity is null)
            {
                entity = new UserSettings { UserId = userId };
                _settingsDb.UserSettings.Add(entity);
            }

            entity.FinancialChatBulkDecisions = enabled;
            entity.UpdatedAt = DateTime.UtcNow;
            await _settingsDb.SaveChangesAsync(ct);
        }

        /// <inheritdoc />
        public async Task<bool> IsFinancialChatInterruptOnFollowUpEnabledAsync(CancellationToken ct = default)
        {
            return await _settingsDb.UserSettings.AsNoTracking()
                .Where(settings => settings.UserId == _currentUser.UserId)
                .Select(settings => settings.FinancialChatInterruptOnFollowUp)
                .SingleOrDefaultAsync(ct);
        }

        /// <inheritdoc />
        public async Task UpdateFinancialChatInterruptOnFollowUpAsync(bool enabled, CancellationToken ct = default)
        {
            var owner = _currentUser.UserId;
            var settings = await _settingsDb.UserSettings.SingleOrDefaultAsync(item => item.UserId == owner, ct);
            if (settings is null)
            {
                settings = new UserSettings { UserId = owner };
                _settingsDb.UserSettings.Add(settings);
            }

            settings.FinancialChatInterruptOnFollowUp = enabled;
            settings.UpdatedAt = DateTime.UtcNow;
            await _settingsDb.SaveChangesAsync(ct);
        }

        /// <inheritdoc />
        public async Task<bool> IsFinancialChatGeneralWebSearchEnabledAsync(CancellationToken ct = default)
        {
            var owner = _currentUser.UserId;
            return await _settingsDb.UserSettings.AsNoTracking()
                .Where(settings => settings.UserId == owner)
                .Select(settings => settings.FinancialChatGeneralWebSearch)
                .FirstOrDefaultAsync(ct);
        }

        /// <inheritdoc />
        public async Task UpdateFinancialChatGeneralWebSearchAsync(bool enabled, CancellationToken ct = default)
        {
            var owner = _currentUser.UserId;
            var settings = await _settingsDb.UserSettings.FirstOrDefaultAsync(item => item.UserId == owner, ct);
            if (settings is null)
            {
                settings = new UserSettings { UserId = owner };
                _settingsDb.UserSettings.Add(settings);
            }

            settings.FinancialChatGeneralWebSearch = enabled;
            settings.UpdatedAt = DateTime.UtcNow;
            await _settingsDb.SaveChangesAsync(ct);
        }

        /// <inheritdoc />
        public async Task<bool?> GetOpenLastChatAsync(CancellationToken ct = default)
        {
            return await _settingsDb.UserSettings
                .AsNoTracking()
                .Where(settings => settings.UserId == _currentUser.UserId)
                .Select(settings => settings.OpenLastFinancialChat)
                .FirstOrDefaultAsync(ct);
        }

        /// <inheritdoc />
        public async Task UpdateOpenLastChatAsync(bool openLastChat, CancellationToken ct = default)
        {
            var entity = await _settingsDb.UserSettings
                .FirstOrDefaultAsync(settings => settings.UserId == _currentUser.UserId, ct);
            if (entity is null)
            {
                entity = new UserSettings { UserId = _currentUser.UserId };
                _settingsDb.UserSettings.Add(entity);
            }

            entity.OpenLastFinancialChat = openLastChat;
            entity.UpdatedAt = DateTime.UtcNow;
            await _settingsDb.SaveChangesAsync(ct);
        }

        /// <inheritdoc />
        public async Task<bool> IsChatDictationAutoSendEnabledAsync(CancellationToken ct = default)
        {
            return await _settingsDb.UserSettings
                .AsNoTracking()
                .Where(settings => settings.UserId == _currentUser.UserId)
                .Select(settings => (bool?)settings.ChatDictationAutoSend)
                .FirstOrDefaultAsync(ct) ?? false;
        }

        /// <inheritdoc />
        public async Task UpdateChatDictationAutoSendAsync(bool enabled, CancellationToken ct = default)
        {
            var entity = await _settingsDb.UserSettings
                .FirstOrDefaultAsync(settings => settings.UserId == _currentUser.UserId, ct);
            if (entity is null)
            {
                entity = new UserSettings { UserId = _currentUser.UserId };
                _settingsDb.UserSettings.Add(entity);
            }

            entity.ChatDictationAutoSend = enabled;
            entity.UpdatedAt = DateTime.UtcNow;
            await _settingsDb.SaveChangesAsync(ct);
        }

        /// <inheritdoc />
        public async Task<string?> GetChatContextStrategyKeyAsync(CancellationToken ct = default)
        {
            return await _settingsDb.UserSettings
                .AsNoTracking()
                .Where(settings => settings.UserId == _currentUser.UserId)
                .Select(settings => settings.ChatContextStrategyKey)
                .FirstOrDefaultAsync(ct);
        }

        /// <inheritdoc />
        public async Task UpdateChatContextStrategyKeyAsync(string key, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(key) || key.Length > 32)
            {
                throw new ArgumentException("Choose a supported chat context strategy.", nameof(key));
            }

            var entity = await _settingsDb.UserSettings
                .FirstOrDefaultAsync(settings => settings.UserId == _currentUser.UserId, ct);
            if (entity is null)
            {
                entity = new UserSettings { UserId = _currentUser.UserId };
                _settingsDb.UserSettings.Add(entity);
            }

            entity.ChatContextStrategyKey = key;
            entity.UpdatedAt = DateTime.UtcNow;
            await _settingsDb.SaveChangesAsync(ct);
        }

        /// <inheritdoc />
        public async Task<ChatHistoryRetentionPeriod> GetChatHistoryRetentionPeriodAsync(
            CancellationToken ct = default)
        {
            var retentionPeriod = await _settingsDb.UserSettings
                .AsNoTracking()
                .Where(settings => settings.UserId == _currentUser.UserId)
                .Select(settings => (ChatHistoryRetentionPeriod?)settings.ChatHistoryRetentionPeriod)
                .FirstOrDefaultAsync(ct);
            return retentionPeriod.HasValue && Enum.IsDefined(retentionPeriod.Value)
                ? retentionPeriod.Value
                : ChatHistoryRetentionPeriod.Never;
        }

        /// <inheritdoc />
        public async Task<ChatHistoryRetentionPeriod> UpdateChatHistoryRetentionPeriodAsync(
            ChatHistoryRetentionPeriod retentionPeriod,
            CancellationToken ct = default)
        {
            if (!Enum.IsDefined(retentionPeriod))
            {
                throw new InvalidOperationException("Select a valid chat history duration.");
            }

            var entity = await _settingsDb.UserSettings
                .FirstOrDefaultAsync(settings => settings.UserId == _currentUser.UserId, ct);
            if (entity == null)
            {
                entity = new UserSettings { UserId = _currentUser.UserId };
                _settingsDb.UserSettings.Add(entity);
            }

            entity.ChatHistoryRetentionPeriod = retentionPeriod;
            entity.UpdatedAt = DateTime.UtcNow;
            await _settingsDb.SaveChangesAsync(ct);
            return entity.ChatHistoryRetentionPeriod;
        }

        /// <inheritdoc />
        public async Task<bool> IsFinancialAdvisorEnabledAsync(CancellationToken ct = default)
        {
            return await _settingsDb.UserSettings
                .AsNoTracking()
                .Where(settings => settings.UserId == _currentUser.UserId)
                .Select(settings => (bool?)settings.FinancialAdvisorEnabled)
                .FirstOrDefaultAsync(ct) ?? false;
        }

        /// <inheritdoc />
        public async Task<bool> UpdateFinancialAdvisorEnabledAsync(
            bool enabled,
            CancellationToken ct = default)
        {
            var entity = await _settingsDb.UserSettings
                .FirstOrDefaultAsync(settings => settings.UserId == _currentUser.UserId, ct);
            if (entity == null)
            {
                entity = new UserSettings { UserId = _currentUser.UserId };
                _settingsDb.UserSettings.Add(entity);
            }

            entity.FinancialAdvisorEnabled = enabled;
            entity.UpdatedAt = DateTime.UtcNow;
            await _settingsDb.SaveChangesAsync(ct);
            return entity.FinancialAdvisorEnabled;
        }

        /// <inheritdoc />
        public async Task<bool> IsExternalResearchEnabledAsync(CancellationToken ct = default)
        {
            return await _settingsDb.UserSettings
                .AsNoTracking()
                .Where(settings => settings.UserId == _currentUser.UserId)
                .Select(settings => (bool?)settings.ExternalResearchEnabled)
                .FirstOrDefaultAsync(ct) ?? false;
        }

        /// <inheritdoc />
        public async Task<bool> UpdateExternalResearchEnabledAsync(
            bool enabled,
            CancellationToken ct = default)
        {
            var entity = await _settingsDb.UserSettings
                .FirstOrDefaultAsync(settings => settings.UserId == _currentUser.UserId, ct);
            if (entity == null)
            {
                entity = new UserSettings { UserId = _currentUser.UserId };
                _settingsDb.UserSettings.Add(entity);
            }

            entity.ExternalResearchEnabled = enabled;
            entity.UpdatedAt = DateTime.UtcNow;
            await _settingsDb.SaveChangesAsync(ct);
            return entity.ExternalResearchEnabled;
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
        public async Task<bool> IsUnprocessedTransactionsEnabledAsync(CancellationToken ct = default)
        {
            var settings = await GetFinancialSettingsAsync(ct);
            return settings.UnprocessedTransactionsEnabled;
        }

        /// <inheritdoc />
        public async Task<DocumentPasswordStatus> GetDocumentPasswordStatusAsync(CancellationToken ct = default)
        {
            var isSet = await _settingsDb.UserSettings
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

            var entity = await _settingsDb.UserSettings
                .FirstOrDefaultAsync(settings => settings.UserId == _currentUser.UserId, ct);
            if (entity == null)
            {
                entity = new UserSettings { UserId = _currentUser.UserId };
                _settingsDb.UserSettings.Add(entity);
            }

            string? currentDocumentPassword = null;
            if (entity.ProtectedDocumentPassword != null)
            {
                currentDocumentPassword = _documentPasswordProtector.Unprotect(
                    entity.ProtectedDocumentPassword);
                var currentValue = request.CurrentPasswordOrOtp?.Trim();
                var currentPasswordMatches = !string.IsNullOrEmpty(currentValue) &&
                    string.Equals(
                        currentDocumentPassword,
                        currentValue,
                        StringComparison.Ordinal);
                var otpMatches = !string.IsNullOrEmpty(currentValue) &&
                    entity.DocumentPasswordResetCodeHash != null &&
                    entity.DocumentPasswordResetCodeExpiresAt >= DateTime.UtcNow &&
                    _verificationCodeService.Verify(currentValue, entity.DocumentPasswordResetCodeHash);

                if (!currentPasswordMatches && !otpMatches)
                    throw new InvalidOperationException("The current document password or one-time code is incorrect.");
            }

            var previousProtectedPassword = entity.ProtectedDocumentPassword;
            var previousResetCodeHash = entity.DocumentPasswordResetCodeHash;
            var previousResetCodeExpiresAt = entity.DocumentPasswordResetCodeExpiresAt;
            var previousUpdatedAt = entity.UpdatedAt;
            entity.ProtectedDocumentPassword = _documentPasswordProtector.Protect(request.Password);
            entity.DocumentPasswordResetCodeHash = null;
            entity.DocumentPasswordResetCodeExpiresAt = null;
            entity.UpdatedAt = DateTime.UtcNow;
            await _settingsDb.SaveChangesAsync(ct);

            try
            {
                await _documentPasswordRotationService.RotateAsync(
                    currentDocumentPassword,
                    request.Password,
                    currentDocumentPassword == null || request.ReprotectExistingDocuments,
                    ct);
            }
            catch
            {
                entity.ProtectedDocumentPassword = previousProtectedPassword;
                entity.DocumentPasswordResetCodeHash = previousResetCodeHash;
                entity.DocumentPasswordResetCodeExpiresAt = previousResetCodeExpiresAt;
                entity.UpdatedAt = previousUpdatedAt;
                await _settingsDb.SaveChangesAsync(CancellationToken.None);
                throw;
            }

            return new DocumentPasswordStatus(true);
        }

        /// <inheritdoc />
        public async Task<string?> GetDocumentPasswordAsync(CancellationToken ct = default)
        {
            var protectedPassword = await _settingsDb.UserSettings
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
            var settings = await _settingsDb.UserSettings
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
            await _settingsDb.SaveChangesAsync(ct);
            await _authNotificationService.SendDocumentPasswordResetOtpAsync(
                user.Email,
                user.Name,
                code,
                _authenticationOptions.PasswordResetCodeMinutes,
                ct);
        }

        /// <inheritdoc />
        public async Task<FinancialChatProviderChoice?> GetFinancialChatProviderOverrideAsync(CancellationToken ct = default)
        {
            return await _settingsDb.FinancialChatProviderSettings.AsNoTracking()
                .Where(item => item.Id == FinancialChatProviderSettingId)
                .Select(item => new FinancialChatProviderChoice(item.Provider, item.Model, item.Reasoning))
                .SingleOrDefaultAsync(ct);
        }

        /// <inheritdoc />
        public async Task SaveFinancialChatProviderOverrideAsync(FinancialChatProviderChoice? choice, CancellationToken ct = default)
        {
            if (!_currentUser.IsSuperAdminSession)
            {
                throw new UnauthorizedAccessException("A SuperAdmin session is required to change the Financial Chat provider.");
            }

            if (choice is not null &&
                (string.IsNullOrWhiteSpace(choice.Provider) || string.IsNullOrWhiteSpace(choice.Model) ||
                    choice.Provider.Length > 40 || choice.Model.Length > 120 || choice.Reasoning is { Length: > 20 }))
            {
                throw new ArgumentException("The provider override is incomplete or invalid.", nameof(choice));
            }

            var row = await _settingsDb.FinancialChatProviderSettings
                .SingleOrDefaultAsync(item => item.Id == FinancialChatProviderSettingId, ct);
            if (choice is null)
            {
                if (row is null) return;
                _settingsDb.FinancialChatProviderSettings.Remove(row);
            }
            else
            {
                if (row is null)
                {
                    row = new FinancialChatProviderSetting { Id = FinancialChatProviderSettingId };
                    _settingsDb.FinancialChatProviderSettings.Add(row);
                }

                row.Provider = choice.Provider!;
                row.Model = choice.Model!;
                row.Reasoning = choice.Reasoning;
            }

            await _settingsDb.SaveChangesAsync(ct);
        }

        private static NotificationSettings ToNotificationSettings(UserSettings settings)
        {
            return new NotificationSettings(
                settings.PaySlipUploadRemindersEnabled,
                settings.BudgetPeriodUpdatesEnabled,
                settings.BudgetFinalizationUpdatesEnabled,
                settings.GeneratedReportEmailsEnabled);
        }

        private static SpendingAnalysisPeriod ToSpendingAnalysisPeriod(SpendingAnalysisPeriod? value)
        {
            return value.HasValue && Enum.IsDefined(value.Value)
                ? value.Value
                : SpendingAnalysisPeriod.PreviousMonth;
        }

        private static SavingsContributionPeriod ToSavingsContributionPeriod(SavingsContributionPeriod? value)
        {
            return value.HasValue && Enum.IsDefined(value.Value)
                ? value.Value
                : SavingsContributionPeriod.PreviousMonth;
        }

        private static BudgetReportContentSettings ToBudgetReportContentSettings(UserSettings? settings)
        {
            return new BudgetReportContentSettings(
                includeBudgets: true,
                includeIncomeBreakdown: settings?.BudgetReportIncomeBreakdownEnabled ?? true,
                includeTransactionsBreakdown: settings?.BudgetReportTransactionsBreakdownEnabled ?? true,
                includeSavingsBreakdown: settings?.BudgetReportSavingsBreakdownEnabled ?? true,
                includeAiInsights: settings?.BudgetReportAiInsightsEnabled ?? false,
                includeBenefits: settings?.BudgetReportBenefitsEnabled ?? true);
        }
    }
}
