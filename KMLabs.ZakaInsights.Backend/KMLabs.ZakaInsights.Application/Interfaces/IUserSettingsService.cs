using KMLabs.ZakaInsights.DTOs.Settings;
using KMLabs.ZakaInsights.Domain.Settings;

namespace KMLabs.ZakaInsights.Application.Interfaces
{
    /// <summary>
    /// Provides user-specific application settings.
    /// </summary>
    public interface IUserSettingsService
    {
        /// <summary>
        /// Gets the signed-in user's financial settings.
        /// </summary>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The user's financial settings.</returns>
        Task<FinancialSettings> GetFinancialSettingsAsync(CancellationToken ct = default);

        /// <summary>
        /// Updates the signed-in user's financial settings.
        /// </summary>
        /// <param name="settings">The financial settings to save.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The saved financial settings.</returns>
        Task<FinancialSettings> UpdateFinancialSettingsAsync(
            FinancialSettings settings,
            CancellationToken ct = default);

        /// <summary>
        /// Gets the signed-in user's optional email notification preferences.
        /// </summary>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The user's optional email notification preferences.</returns>
        Task<NotificationSettings> GetNotificationSettingsAsync(CancellationToken ct = default);

        /// <summary>
        /// Updates the signed-in user's optional email notification preferences.
        /// </summary>
        /// <param name="request">The notification preferences to save.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The saved optional email notification preferences.</returns>
        Task<NotificationSettings> UpdateNotificationSettingsAsync(
            UpdateNotificationSettingsRequest request,
            CancellationToken ct = default);

        /// <summary>Gets the signed-in user's explicit choice for opening a conversation.</summary>
        /// <param name="ct">Stops the settings read when cancelled.</param>
        /// <returns>Null for app-default behavior, otherwise whether to reopen the last chat.</returns>
        Task<bool?> GetOpenLastChatAsync(CancellationToken ct = default);

        /// <summary>Reads the authenticated account's tool restrictions and explicit write opt-ins.</summary>
        /// <param name="ct">Cancels the settings query.</param>
        /// <returns>The stored preference JSON, or null for default grants.</returns>
        Task<string?> GetFinancialToolPermissionPreferencesAsync(CancellationToken ct = default);

        /// <summary>Saves the authenticated account's validated assistant scope preferences.</summary>
        /// <param name="scopes">The serialized financial tool preferences.</param>
        /// <param name="ct">Cancels this change.</param>
        /// <returns>A task that completes when these preferences are saved.</returns>
        Task UpdateFinancialToolPermissionPreferencesAsync(string scopes, CancellationToken ct = default);

        /// <summary>Reads the account's explicit opt-in for eligible auto-approved chat writes.</summary>
        /// <param name="ct">Cancels the preference lookup.</param>
        /// <returns>False when the account has not opted in.</returns>
        Task<bool> IsFinancialChatAutoWriteApprovalEnabledAsync(CancellationToken ct = default);

        /// <summary>Saves only the account's chat write approval preference.</summary>
        /// <param name="enabled">Whether eligible operations can be approved without a manual decision.</param>
        /// <param name="ct">Cancels the save.</param>
        /// <returns>A task that completes when the preference is saved.</returns>
        Task UpdateFinancialChatAutoWriteApprovalAsync(bool enabled, CancellationToken ct = default);

        /// <summary>Reads the saved individual-versus-bulk decision preference.</summary>
        /// <param name="ct">Cancels the preference lookup.</param>
        /// <returns>True only for a saved bulk preference.</returns>
        Task<bool> IsFinancialChatBulkDecisionsEnabledAsync(CancellationToken ct = default);

        /// <summary>Saves the manual decision style without affecting Auto approve.</summary>
        /// <param name="enabled">Whether the user chooses bulk decisions.</param>
        /// <param name="ct">Cancels the save.</param>
        /// <returns>A task that completes when the preference is saved.</returns>
        Task UpdateFinancialChatBulkDecisionsAsync(bool enabled, CancellationToken ct = default);

        /// <summary>Gets the signed-in owner's public web search preference. The default is off.</summary>
        /// <param name="ct">Cancels the preference lookup.</param>
        /// <returns>True only if the owner explicitly enabled public search.</returns>
        Task<bool> IsFinancialChatGeneralWebSearchEnabledAsync(CancellationToken ct = default);

        /// <summary>Saves the public web search preference for the signed-in owner.</summary>
        /// <param name="enabled">Whether public search should be available.</param>
        /// <param name="ct">Cancels the save.</param>
        Task UpdateFinancialChatGeneralWebSearchAsync(bool enabled, CancellationToken ct = default);

        /// <summary>Gets whether the signed-in user wants follow-ups to interrupt the active response.</summary>
        Task<bool> IsFinancialChatInterruptOnFollowUpEnabledAsync(CancellationToken ct = default);

        /// <summary>Updates how the signed-in user's Financial Chat handles follow-ups.</summary>
        Task UpdateFinancialChatInterruptOnFollowUpAsync(bool enabled, CancellationToken ct = default);

        /// <summary>Saves how the signed-in user's Financial Chat opens.</summary>
        /// <param name="openLastChat">Whether to reopen the last retained conversation.</param>
        /// <param name="ct">Stops the settings update when cancelled.</param>
        Task UpdateOpenLastChatAsync(bool openLastChat, CancellationToken ct = default);

        /// <summary>Gets whether the signed-in account has opted into automatic dictation sending.</summary>
        /// <param name="ct">Stops the settings query when cancelled.</param>
        /// <returns>True only when automatically sending is enabled for this account.</returns>
        Task<bool> IsChatDictationAutoSendEnabledAsync(CancellationToken ct = default);

        /// <summary>Updates the signed-in account's Financial Chat dictation behavior.</summary>
        /// <param name="enabled">Whether to send an eligible successful dictation automatically.</param>
        /// <param name="ct">Stops the settings update when cancelled.</param>
        Task UpdateChatDictationAutoSendAsync(bool enabled, CancellationToken ct = default);

        /// <summary>Gets the signed-in user's persisted Financial Chat context selection.</summary>
        /// <param name="ct">Stops the settings query when cancelled.</param>
        /// <returns>The saved key, or null for existing behavior.</returns>
        Task<string?> GetChatContextStrategyKeyAsync(CancellationToken ct = default);

        /// <summary>Persists the signed-in user's validated Financial Chat context selection.</summary>
        /// <param name="key">The strategy selected from the application catalog.</param>
        /// <param name="ct">Stops the settings update when cancelled.</param>
        Task UpdateChatContextStrategyKeyAsync(string key, CancellationToken ct = default);

        /// <summary>
        /// Gets the signed-in user's retention period for persistent AI conversations.
        /// </summary>
        /// <param name="ct">Stops the database query when cancellation is requested.</param>
        /// <returns>
        /// The saved retention period, or <see cref="ChatHistoryRetentionPeriod.Never"/>
        /// when the user has not selected a duration.
        /// </returns>
        Task<ChatHistoryRetentionPeriod> GetChatHistoryRetentionPeriodAsync(
            CancellationToken ct = default);

        /// <summary>
        /// Validates and updates the signed-in user's retention period for persistent AI conversations.
        /// </summary>
        /// <param name="retentionPeriod">The supported retention duration to save.</param>
        /// <param name="ct">Stops the database update when cancellation is requested.</param>
        /// <returns>The persisted retention period.</returns>
        /// <exception cref="InvalidOperationException">The supplied retention value is not supported.</exception>
        Task<ChatHistoryRetentionPeriod> UpdateChatHistoryRetentionPeriodAsync(
            ChatHistoryRetentionPeriod retentionPeriod,
            CancellationToken ct = default);

        /// <summary>
        /// Indicates whether AI-generated financial guidance is enabled for the signed-in user.
        /// </summary>
        /// <param name="ct">Stops the database query when cancellation is requested.</param>
        /// <returns><see langword="true"/> when the financial advisor is enabled; otherwise <see langword="false"/>.</returns>
        Task<bool> IsFinancialAdvisorEnabledAsync(CancellationToken ct = default);

        /// <summary>
        /// Updates whether the signed-in user permits AI-generated financial guidance.
        /// </summary>
        /// <param name="enabled">The financial-advisor preference to persist.</param>
        /// <param name="ct">Stops the database update when cancellation is requested.</param>
        /// <returns>The persisted financial-advisor preference.</returns>
        Task<bool> UpdateFinancialAdvisorEnabledAsync(
            bool enabled,
            CancellationToken ct = default);

        /// <summary>
        /// Indicates whether the signed-in user permits current public information to be researched online.
        /// </summary>
        /// <param name="ct">Stops the database query when cancellation is requested.</param>
        /// <returns><see langword="true"/> when external research is enabled; otherwise <see langword="false"/>.</returns>
        Task<bool> IsExternalResearchEnabledAsync(CancellationToken ct = default);

        /// <summary>
        /// Updates whether current public information may be researched for the signed-in user's conversations.
        /// </summary>
        /// <param name="enabled">The external-research preference to persist.</param>
        /// <param name="ct">Stops the database update when cancellation is requested.</param>
        /// <returns>The persisted external-research preference.</returns>
        Task<bool> UpdateExternalResearchEnabledAsync(
            bool enabled,
            CancellationToken ct = default);

        /// <summary>
        /// Indicates whether internal transfer matching is enabled for the signed-in user.
        /// </summary>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns><c>true</c> when internal transfer matching is enabled; otherwise <c>false</c>.</returns>
        Task<bool> IsInternalTransferMatchingEnabledAsync(CancellationToken ct = default);

        /// <summary>
        /// Indicates whether cross-bank transfer matching is enabled for the signed-in user.
        /// </summary>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns><c>true</c> when cross-bank transfer matching is enabled; otherwise <c>false</c>.</returns>
        Task<bool> IsCrossBankTransferMatchingEnabledAsync(CancellationToken ct = default);

        /// <summary>
        /// Indicates whether transactions without money-in, money-out or fee values are displayed for the signed-in user.
        /// </summary>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns><c>true</c> when unprocessed transactions are displayed; otherwise <c>false</c>.</returns>
        Task<bool> IsUnprocessedTransactionsEnabledAsync(CancellationToken ct = default);

        /// <summary>Gets the host-wide interactive Financial Chat provider override, if set.</summary>
        /// <param name="ct">Stops the settings query when cancelled.</param>
        /// <returns>The saved override, or null to follow host configuration.</returns>
        Task<FinancialChatProviderChoice?> GetFinancialChatProviderOverrideAsync(CancellationToken ct = default);

        /// <summary>Saves a validated host-wide Financial Chat provider override, or clears it.</summary>
        /// <param name="choice">The validated selection, or null to follow host configuration.</param>
        /// <param name="ct">Stops the settings update when cancelled.</param>
        /// <exception cref="UnauthorizedAccessException">The caller is not a verified SuperAdmin session.</exception>
        Task SaveFinancialChatProviderOverrideAsync(FinancialChatProviderChoice? choice, CancellationToken ct = default);

        /// <summary>
        /// Gets the document-password configuration state for the signed-in user.
        /// </summary>
        Task<DocumentPasswordStatus> GetDocumentPasswordStatusAsync(CancellationToken ct = default);

        /// <summary>
        /// Saves a new document password for the signed-in user and reprotects retained uploads.
        /// </summary>
        Task<DocumentPasswordStatus> UpdateDocumentPasswordAsync(
            UpdateDocumentPasswordRequest request,
            CancellationToken ct = default);

        /// <summary>
        /// Gets the document password for document generation.
        /// </summary>
        Task<string?> GetDocumentPasswordAsync(CancellationToken ct = default);

        /// <summary>
        /// Sends a one-time code that can authorize a document password reset.
        /// </summary>
        Task RequestDocumentPasswordResetCodeAsync(CancellationToken ct = default);
    }
}
