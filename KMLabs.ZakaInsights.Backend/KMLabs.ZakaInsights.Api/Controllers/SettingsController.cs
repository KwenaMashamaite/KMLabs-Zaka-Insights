using KMLabs.ZakaInsights.Api.Auth;
using KMLabs.ZakaInsights.Api.Models;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.DTOs.Settings;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using KMLabs.ZakaInsights.Agents.Interfaces;
using KMLabs.ZakaInsights.Agents.Services;
using KMLabs.ZakaInsights.Agents.Permissions;
using KMLabs.ZakaInsights.Application.Security;

namespace KMLabs.ZakaInsights.Api.Controllers
{
    /// <summary>
    /// Provides user settings endpoints.
    /// </summary>
    [ApiController]
    [Route("api/settings")]
    [Authorize]
    public sealed class SettingsController : ControllerBase
    {
        private readonly IUserSettingsService _userSettingsService;
        private readonly IBudgetDocumentDeliverySettingsService _budgetDocumentDeliverySettingsService;
        private readonly IPaySlipUploadReminderSettingsService _paySlipUploadReminderSettingsService;
        private readonly IChatHistoryService _chatHistoryService;
        private readonly ICurrentUserContext _currentUser;

        /// <summary>
        /// Creates a new settings controller.
        /// </summary>
        /// <param name="userSettingsService">The service that manages user settings.</param>
        /// <param name="budgetDocumentDeliverySettingsService">The service that manages automated budget report delivery settings.</param>
        /// <param name="paySlipUploadReminderSettingsService">The service that manages payslip and budget setup reminder settings.</param>
        /// <param name="chatHistoryService">The agent service that manages persistent conversations.</param>
        /// <param name="currentUser">The authenticated user context.</param>
        public SettingsController(
            IUserSettingsService userSettingsService,
            IBudgetDocumentDeliverySettingsService budgetDocumentDeliverySettingsService,
            IPaySlipUploadReminderSettingsService paySlipUploadReminderSettingsService,
            IChatHistoryService chatHistoryService,
            ICurrentUserContext currentUser)
        {
            _userSettingsService = userSettingsService;
            _budgetDocumentDeliverySettingsService = budgetDocumentDeliverySettingsService;
            _paySlipUploadReminderSettingsService = paySlipUploadReminderSettingsService;
            _chatHistoryService = chatHistoryService;
            _currentUser = currentUser;
        }

        /// <summary>Gets the SuperAdmin's available and effective Financial Chat provider settings.</summary>
        /// <param name="catalog">The host-managed provider catalog.</param>
        /// <param name="ct">Stops the settings query when cancelled.</param>
        /// <returns>The configured catalog, saved override, and effective selection.</returns>
        [HttpGet("~/api/admin/financial-chat/provider")]
        [Authorize(Policy = AuthorizationPolicies.SuperAdminSession)]
        public async Task<IActionResult> GetFinancialChatProviderSettings(
            [FromServices] FinancialChatProviderCatalog catalog,
            CancellationToken ct)
        {
            var saved = await _userSettingsService.GetFinancialChatProviderOverrideAsync(ct);
            return Ok(ApiResponse<FinancialChatProviderSettings>.SuccessResponse(
                "Provider settings retrieved.", catalog.Describe(saved)));
        }

        /// <summary>Validates and saves the Financial Chat provider override, or clears it to follow the host.</summary>
        /// <param name="request">The selected provider, model and effort; all null clears the override.</param>
        /// <param name="catalog">The host-managed provider catalog.</param>
        /// <param name="ct">Stops the settings update when cancelled.</param>
        /// <returns>The effective settings or an error when the requested choice is unavailable.</returns>
        [HttpPut("~/api/admin/financial-chat/provider")]
        [Authorize(Policy = AuthorizationPolicies.SuperAdminSession)]
        public async Task<IActionResult> UpdateFinancialChatProviderSettings(
            [FromBody] FinancialChatProviderChoice request,
            [FromServices] FinancialChatProviderCatalog catalog,
            CancellationToken ct)
        {
            var reset = request is { Provider: null, Model: null, Reasoning: null };
            if (!reset && !catalog.IsSupported(request))
            {
                return BadRequest(ApiResponse<FinancialChatProviderSettings>.ErrorResponse(
                    "Choose a supported provider, model and reasoning combination."));
            }

            var selection = reset ? null : request;
            await _userSettingsService.SaveFinancialChatProviderOverrideAsync(selection, ct);
            return Ok(ApiResponse<FinancialChatProviderSettings>.SuccessResponse(
                "Provider settings saved.", catalog.Describe(selection)));
        }

        /// <summary>Gets the signed-in user’s Financial Chat follow-up preference.</summary>
        [HttpGet("ai/follow-up")]
        public async Task<IActionResult> GetFinancialChatFollowUp(CancellationToken ct)
        {
            var interrupt = await _userSettingsService.IsFinancialChatInterruptOnFollowUpEnabledAsync(ct);
            var mode = interrupt ? FinancialChatFollowUpSettings.Immediate : FinancialChatFollowUpSettings.Queue;
            return Ok(ApiResponse<FinancialChatFollowUpSettings>.SuccessResponse("Follow-up preference retrieved.", new(mode)));
        }

        /// <summary>Saves how Financial Chat handles follow-ups while a response is active.</summary>
        [HttpPut("ai/follow-up")]
        public async Task<IActionResult> UpdateFinancialChatFollowUp(
            [FromBody] FinancialChatFollowUpSettings request, CancellationToken ct)
        {
            if (request.Mode is not (FinancialChatFollowUpSettings.Queue or FinancialChatFollowUpSettings.Immediate))
            {
                return BadRequest(ApiResponse<FinancialChatFollowUpSettings>.ErrorResponse("Choose Queue or Send immediately."));
            }

            await _userSettingsService.UpdateFinancialChatInterruptOnFollowUpAsync(
                request.Mode == FinancialChatFollowUpSettings.Immediate, ct);
            return Ok(ApiResponse<FinancialChatFollowUpSettings>.SuccessResponse("Follow-up preference updated.", request));
        }

        /// <summary>
        /// Gets the signed-in user's AI preferences and persistent-conversation availability.
        /// </summary>
        /// <param name="ct">Stops the settings query when the request is cancelled.</param>
        /// <returns>An API response containing optional AI capabilities, persistence availability, and the saved history duration.</returns>
        [HttpGet("ai")]
        public async Task<IActionResult> GetAiSettings(CancellationToken ct)
        {
            var retentionPeriod = await _userSettingsService.GetChatHistoryRetentionPeriodAsync(ct);
            var financialAdvisorEnabled = await _userSettingsService.IsFinancialAdvisorEnabledAsync(ct);
            var externalResearchEnabled = await _userSettingsService.IsExternalResearchEnabledAsync(ct);
            var settings = new AiSettings(
                _chatHistoryService.PersistentStorageEnabled,
                retentionPeriod,
                financialAdvisorEnabled,
                externalResearchEnabled);
            return Ok(ApiResponse<AiSettings>.SuccessResponse(
                "AI settings retrieved successfully.",
                settings));
        }

        /// <summary>
        /// Updates the signed-in user's AI preferences and removes expired persistent history when applicable.
        /// </summary>
        /// <param name="request">The AI preferences to save, including optional capabilities and history retention.</param>
        /// <param name="ct">Stops the settings update or history cleanup when the request is cancelled.</param>
        /// <returns>
        /// An API response containing the saved settings, or a validation error when the requested
        /// retention duration is unsupported.
        /// </returns>
        [HttpPut("ai")]
        public async Task<IActionResult> UpdateAiSettings(
            [FromBody] UpdateAiSettingsRequest request,
            CancellationToken ct)
        {
            try
            {
                var retentionPeriod = await _userSettingsService.GetChatHistoryRetentionPeriodAsync(ct);
                if (_chatHistoryService.PersistentStorageEnabled)
                {
                    retentionPeriod = await _userSettingsService.UpdateChatHistoryRetentionPeriodAsync(
                        request.ChatHistoryRetentionPeriod,
                        ct);
                    await _chatHistoryService.DeleteExpiredAsync(
                        _currentUser.UserId,
                        retentionPeriod,
                        ct);
                }

                var financialAdvisorEnabled = await _userSettingsService.UpdateFinancialAdvisorEnabledAsync(
                    request.FinancialAdvisorEnabled,
                    ct);
                var externalResearchEnabled = await _userSettingsService.UpdateExternalResearchEnabledAsync(
                    request.ExternalResearchEnabled,
                    ct);
                var settings = new AiSettings(
                    _chatHistoryService.PersistentStorageEnabled,
                    retentionPeriod,
                    financialAdvisorEnabled,
                    externalResearchEnabled);
                return Ok(ApiResponse<AiSettings>.SuccessResponse(
                    "AI settings updated successfully.",
                    settings));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse<object>.ErrorResponse(ex.Message));
            }
        }

        /// <summary>
        /// Gets the signed-in user's financial settings.
        /// </summary>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The user's financial settings.</returns>
        [HttpGet("financial")]
        public async Task<IActionResult> GetFinancialSettings(CancellationToken ct)
        {
            var settings = await _userSettingsService.GetFinancialSettingsAsync(ct);
            var result = ApiResponse<FinancialSettings>.SuccessResponse(
                "Financial settings retrieved successfully.",
                settings);

            return Ok(result);
        }

        /// <summary>
        /// Updates the signed-in user's financial settings.
        /// </summary>
        /// <param name="request">The financial settings to save.</param>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The saved financial settings.</returns>
        [HttpPut("financial")]
        public async Task<IActionResult> UpdateFinancialSettings(
            [FromBody] FinancialSettings request,
            CancellationToken ct)
        {
            try
            {
                var settings = await _userSettingsService.UpdateFinancialSettingsAsync(request, ct);
                var result = ApiResponse<FinancialSettings>.SuccessResponse(
                    "Financial settings updated successfully.",
                    settings);

                return Ok(result);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse<object>.ErrorResponse(ex.Message));
            }
        }

        /// <summary>
        /// Gets the signed-in user's optional email notification preferences.
        /// </summary>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The user's optional email notification preferences.</returns>
        [HttpGet("notifications")]
        public async Task<IActionResult> GetNotificationSettings(CancellationToken ct)
        {
            var settings = await _userSettingsService.GetNotificationSettingsAsync(ct);
            return Ok(ApiResponse<NotificationSettings>.SuccessResponse(
                "Notification settings retrieved successfully.",
                settings));
        }

        /// <summary>
        /// Updates the signed-in user's optional email notification preferences.
        /// </summary>
        /// <param name="request">The notification preferences to save.</param>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The saved optional email notification preferences.</returns>
        [HttpPut("notifications")]
        public async Task<IActionResult> UpdateNotificationSettings(
            [FromBody] UpdateNotificationSettingsRequest request,
            CancellationToken ct)
        {
            var settings = await _userSettingsService.UpdateNotificationSettingsAsync(request, ct);
            return Ok(ApiResponse<NotificationSettings>.SuccessResponse(
                "Notification settings updated successfully.",
                settings));
        }

        /// <summary>
        /// Gets the signed-in user's effective automated budget report delivery schedule.
        /// </summary>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The user's override or the configured default delivery schedule.</returns>
        [HttpGet("budget-document-delivery")]
        public async Task<IActionResult> GetBudgetDocumentDeliverySettings(CancellationToken ct)
        {
            var settings = await _budgetDocumentDeliverySettingsService.GetAsync(ct);
            return Ok(ApiResponse<BudgetDocumentDeliverySettings>.SuccessResponse(
                "Budget report delivery settings retrieved successfully.",
                settings));
        }

        /// <summary>
        /// Validates and updates the signed-in user's automated budget report delivery schedule.
        /// </summary>
        /// <param name="request">The default-selection or user-specific schedule to save.</param>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The effective saved delivery schedule.</returns>
        [HttpPut("budget-document-delivery")]
        public async Task<IActionResult> UpdateBudgetDocumentDeliverySettings(
            [FromBody] UpdateBudgetDocumentDeliverySettings request,
            CancellationToken ct)
        {
            try
            {
                var settings = await _budgetDocumentDeliverySettingsService.UpdateAsync(request, ct);
                return Ok(ApiResponse<BudgetDocumentDeliverySettings>.SuccessResponse(
                    "Budget report delivery settings updated successfully.",
                    settings));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse<object>.ErrorResponse(ex.Message));
            }
        }

        /// <summary>
        /// Gets the signed-in user's effective payslip and budget setup reminder settings.
        /// </summary>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The user's reminder settings.</returns>
        [HttpGet("payslip-upload-reminders")]
        public async Task<IActionResult> GetPaySlipUploadReminderSettings(CancellationToken ct)
        {
            var settings = await _paySlipUploadReminderSettingsService.GetAsync(ct);
            return Ok(ApiResponse<PaySlipUploadReminderSettings>.SuccessResponse(
                "Payslip reminder settings retrieved successfully.",
                settings));
        }

        /// <summary>
        /// Validates and updates the signed-in user's payslip and budget setup reminder settings.
        /// </summary>
        /// <param name="request">The reminder settings to save.</param>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The effective saved reminder settings.</returns>
        [HttpPut("payslip-upload-reminders")]
        public async Task<IActionResult> UpdatePaySlipUploadReminderSettings(
            [FromBody] UpdatePaySlipUploadReminderSettings request,
            CancellationToken ct)
        {
            try
            {
                var settings = await _paySlipUploadReminderSettingsService.UpdateAsync(request, ct);
                return Ok(ApiResponse<PaySlipUploadReminderSettings>.SuccessResponse(
                    "Payslip reminder settings updated successfully.",
                    settings));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse<object>.ErrorResponse(ex.Message));
            }
        }

        [HttpGet("document-password")]
        public async Task<IActionResult> GetDocumentPasswordStatus(CancellationToken ct)
        {
            var status = await _userSettingsService.GetDocumentPasswordStatusAsync(ct);
            return Ok(ApiResponse<DocumentPasswordStatus>.SuccessResponse(
                "Document password status retrieved successfully.",
                status));
        }

        [HttpPut("document-password")]
        public async Task<IActionResult> UpdateDocumentPassword(
            [FromBody] UpdateDocumentPasswordRequest request,
            CancellationToken ct)
        {
            try
            {
                var status = await _userSettingsService.UpdateDocumentPasswordAsync(request, ct);
                return Ok(ApiResponse<DocumentPasswordStatus>.SuccessResponse(
                    "Document password updated successfully.",
                    status));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse<object>.ErrorResponse(ex.Message));
            }
        }

        [HttpPost("document-password/reset-code")]
        public async Task<IActionResult> RequestDocumentPasswordResetCode(CancellationToken ct)
        {
            try
            {
                await _userSettingsService.RequestDocumentPasswordResetCodeAsync(ct);
                return Ok(ApiResponse<bool>.SuccessResponse(
                    "A one-time code was sent to your registered email address.",
                    true));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ApiResponse<object>.ErrorResponse(ex.Message));
            }
        }

        /// <summary>Gets the signed-in user's hierarchy of capability, sub-area and operation permissions.</summary>
        /// <param name="permissions">The account permission resolver.</param>
        /// <param name="ct">Cancels the query.</param>
        /// <returns>The capability catalog with current grants.</returns>
        [HttpGet("ai/permissions")]
        public async Task<IActionResult> GetAgentToolPermissions([FromServices] IAgentPermissionService permissions, CancellationToken ct)
        {
            var settings = await permissions.GetSettingsAsync(_currentUser.UserId, ct);
            return Ok(ApiResponse<AgentPermissionSettings>.SuccessResponse("Chat tool permissions retrieved.", settings));
        }

        /// <summary>Persists supported changes in the parent and operation permission hierarchy.</summary>
        /// <param name="request">The capability and sub-area grants supplied by the user.</param>
        /// <param name="permissions">The account permission resolver.</param>
        /// <param name="ct">Cancels the update.</param>
        /// <returns>Updated settings or a validation error.</returns>
        [HttpPut("ai/permissions")]
        public async Task<IActionResult> UpdateAgentToolPermissions([FromBody] SaveAgentPermissionsRequest request,
            [FromServices] IAgentPermissionService permissions, CancellationToken ct)
        {
            try
            {
                var settings = await permissions.SaveSettingsAsync(_currentUser.UserId, request, ct);
                return Ok(ApiResponse<AgentPermissionSettings>.SuccessResponse("Chat tool permissions updated.", settings));
            }
            catch (AgentPermissionValidationException)
            {
                return BadRequest(ApiResponse<AgentPermissionSettings>.ErrorResponse("Choose supported chat permission scopes."));
            }
        }

        /// <summary>Gets the owner's separate opt-in preference for public web search in Financial Chat.</summary>
        /// <param name="ct">Cancels the preference lookup.</param>
        /// <returns>The saved preference, off when it was never enabled.</returns>
        [HttpGet("ai/public-web-search")]
        public async Task<IActionResult> GetFinancialChatPublicWebSearch(CancellationToken ct)
        {
            return Ok(ApiResponse<FinancialChatPublicWebSearchSettings>.SuccessResponse(
                "Public web search preference retrieved.",
                new(await _userSettingsService.IsFinancialChatGeneralWebSearchEnabledAsync(ct))));
        }

        /// <summary>Updates only the owner's public web search preference.</summary>
        /// <param name="request">The explicit enable or disable choice.</param>
        /// <param name="ct">Cancels the update.</param>
        /// <returns>The saved preference.</returns>
        [HttpPut("ai/public-web-search")]
        public async Task<IActionResult> UpdateFinancialChatPublicWebSearch(
            [FromBody] FinancialChatPublicWebSearchSettings request, CancellationToken ct)
        {
            await _userSettingsService.UpdateFinancialChatGeneralWebSearchAsync(request.Enabled, ct);
            return Ok(ApiResponse<FinancialChatPublicWebSearchSettings>.SuccessResponse("Public web search preference updated.", request));
        }

        /// <summary>Gets the signed-in account's write approval choice.</summary>
        /// <param name="ct">Cancels the preference lookup.</param>
        /// <returns>The selected approval mode.</returns>
        [HttpGet("ai/write-approval")]
        public async Task<IActionResult> GetFinancialChatWriteApproval(CancellationToken ct)
        {
            var auto = await _userSettingsService.IsFinancialChatAutoWriteApprovalEnabledAsync(ct);
            return Ok(ApiResponse<FinancialChatWriteApprovalSettings>.SuccessResponse(
                "Chat write approval preference retrieved.", new(auto ? "auto" : "manual")));
        }

        /// <summary>Persists the exact supported mode, without enabling any write permissions.</summary>
        /// <param name="request">The explicit manual or auto choice.</param>
        /// <param name="ct">Cancels the update.</param>
        /// <returns>The preference or a validation error.</returns>
        [HttpPut("ai/write-approval")]
        public async Task<IActionResult> UpdateFinancialChatWriteApproval([FromBody] FinancialChatWriteApprovalSettings request,
            CancellationToken ct)
        {
            if (request.Mode is not ("manual" or "auto"))
            {
                return BadRequest(ApiResponse<FinancialChatWriteApprovalSettings>.ErrorResponse("Choose Manual or Auto approve."));
            }

            await _userSettingsService.UpdateFinancialChatAutoWriteApprovalAsync(request.Mode == "auto", ct);
            return Ok(ApiResponse<FinancialChatWriteApprovalSettings>.SuccessResponse("Chat write approval preference updated.", request));
        }

        /// <summary>Gets the saved manual decision style and whether it is currently active.</summary>
        /// <param name="ct">Cancels the settings lookup.</param>
        /// <returns>The saved style even while Auto approve temporarily disables it.</returns>
        [HttpGet("ai/write-decisions")]
        public async Task<IActionResult> GetFinancialChatWriteDecisions(CancellationToken ct)
        {
            var bulk = await _userSettingsService.IsFinancialChatBulkDecisionsEnabledAsync(ct);
            var manual = !await _userSettingsService.IsFinancialChatAutoWriteApprovalEnabledAsync(ct);
            return Ok(ApiResponse<FinancialChatWriteDecisionSettings>.SuccessResponse(
                "Chat write decision preference retrieved.", new(bulk ? "bulk" : "individual", manual)));
        }

        /// <summary>Saves the manual decision style without changing Auto approve.</summary>
        /// <param name="request">The explicitly selected individual or bulk style.</param>
        /// <param name="ct">Cancels the update.</param>
        /// <returns>The confirmed preference, or why it is disabled.</returns>
        [HttpPut("ai/write-decisions")]
        public async Task<IActionResult> UpdateFinancialChatWriteDecisions(
            [FromBody] FinancialChatWriteDecisionSettings request, CancellationToken ct)
        {
            if (request.Mode is not ("individual" or "bulk") ||
                await _userSettingsService.IsFinancialChatAutoWriteApprovalEnabledAsync(ct))
            {
                return BadRequest(ApiResponse<FinancialChatWriteDecisionSettings>.ErrorResponse(
                    "Choose Individual or Bulk while Manual approval is enabled."));
            }

            await _userSettingsService.UpdateFinancialChatBulkDecisionsAsync(request.Mode == "bulk", ct);
            return Ok(ApiResponse<FinancialChatWriteDecisionSettings>.SuccessResponse(
                "Chat write decision preference updated.", new(request.Mode, true)));
        }

        /// <summary>Gets the available, selected and effective context settings.</summary>
        /// <param name="context">The configured Financial Chat context dependency.</param>
        /// <param name="ct">Stops the settings query when cancelled.</param>
        /// <returns>The authoritative settings envelope.</returns>
        [HttpGet("ai/context")]
        public async Task<IActionResult> GetChatContextSettings([FromServices] ChatContextManager context, CancellationToken ct)
        {
            var settings = await context.GetAsync(ct);
            return Ok(ApiResponse<ChatContextSettings>.SuccessResponse("Chat context settings retrieved.", settings));
        }

        /// <summary>Sets a strategy available to the authenticated account.</summary>
        /// <param name="request">The user-selected strategy key.</param>
        /// <param name="context">The configured Financial Chat context dependency.</param>
        /// <param name="ct">Stops the update when cancelled.</param>
        /// <returns>Saved settings, or a validation error when host policy rejects the selection.</returns>
        [HttpPut("ai/context")]
        public async Task<IActionResult> UpdateChatContextSettings([FromBody] UpdateChatContextSettingsRequest request, [FromServices] ChatContextManager context, CancellationToken ct)
        {
            var settings = await context.TrySaveAsync(request.StrategyKey, ct);
            if (settings is null)
            {
                return BadRequest(ApiResponse<ChatContextSettings>.ErrorResponse("Choose an available chat context strategy."));
            }

            return Ok(ApiResponse<ChatContextSettings>.SuccessResponse("Chat context settings updated.", settings));
        }

        /// <summary>Gets the saved preference and host availability.</summary>
        /// <param name="provider">The configured Financial Chat dictation dependency.</param>
        /// <param name="ct">Cancels the settings lookup.</param>
        /// <returns>The account's existing preference without changing it.</returns>
        [HttpGet("ai/dictation")]
        public async Task<IActionResult> GetChatDictationSettings([FromServices] IChatDictationProvider provider, CancellationToken ct)
        {
            var enabled = provider.IsAvailable;
            var autoSend = await _userSettingsService.IsChatDictationAutoSendEnabledAsync(ct);
            var mode = autoSend ? ChatDictationSettings.Send : ChatDictationSettings.Review;
            return Ok(ApiResponse<ChatDictationSettings>.SuccessResponse("Dictation preference retrieved.", new(enabled, mode)));
        }

        /// <summary>Updates the selected behavior for subsequent recordings.</summary>
        /// <param name="request">The supported review or send mode.</param>
        /// <param name="provider">The configured Financial Chat dictation dependency.</param>
        /// <param name="ct">Cancels the settings update.</param>
        /// <returns>The updated settings or a response explaining why the change was rejected.</returns>
        [HttpPut("ai/dictation")]
        public async Task<IActionResult> UpdateChatDictationSettings([FromBody] UpdateChatDictationSettingsRequest request, [FromServices] IChatDictationProvider provider, CancellationToken ct)
        {
            if (!provider.IsAvailable)
            {
                return BadRequest(ApiResponse<ChatDictationSettings>.ErrorResponse("Dictation is unavailable. The preference is unchanged."));
            }

            if (request.Mode is not (ChatDictationSettings.Review or ChatDictationSettings.Send))
            {
                return BadRequest(ApiResponse<ChatDictationSettings>.ErrorResponse("Choose a supported voice input behavior."));
            }

            await _userSettingsService.UpdateChatDictationAutoSendAsync(request.Mode == ChatDictationSettings.Send, ct);
            return Ok(ApiResponse<ChatDictationSettings>.SuccessResponse("Dictation preference updated.", new(true, request.Mode)));
        }

        /// <summary>Gets the saved choice and whether retained conversations are available.</summary>
        /// <param name="ct">Cancels the settings lookup.</param>
        /// <returns>The account's preference without changing it.</returns>
        [HttpGet("ai/opening")]
        public async Task<IActionResult> GetChatOpeningSettings(CancellationToken ct)
        {
            var selected = await _userSettingsService.GetOpenLastChatAsync(ct);
            var mode = selected switch
            {
                true => ChatOpeningSettings.LastChat,
                false => ChatOpeningSettings.NewChat,
                _ => ChatOpeningSettings.AppDefault
            };
            return Ok(ApiResponse<ChatOpeningSettings>.SuccessResponse("Chat opening preference retrieved.",
                new(mode, _chatHistoryService.PersistentStorageEnabled)));
        }

        /// <summary>Saves the signed-in user's explicit choice for opening Financial Chat.</summary>
        /// <param name="request">The new chat or last chat selection.</param>
        /// <param name="ct">Cancels the settings update.</param>
        /// <returns>The saved settings, or a validation error for an unsupported mode.</returns>
        [HttpPut("ai/opening")]
        public async Task<IActionResult> UpdateChatOpeningSettings([FromBody] UpdateChatOpeningSettingsRequest request, CancellationToken ct)
        {
            if (request.Mode is not (ChatOpeningSettings.NewChat or ChatOpeningSettings.LastChat))
            {
                return BadRequest(ApiResponse<ChatOpeningSettings>.ErrorResponse("Choose New chat or My last chat."));
            }

            await _userSettingsService.UpdateOpenLastChatAsync(request.Mode == ChatOpeningSettings.LastChat, ct);
            return Ok(ApiResponse<ChatOpeningSettings>.SuccessResponse("Chat opening preference updated.",
                new(request.Mode, _chatHistoryService.PersistentStorageEnabled)));
        }
    }
}
