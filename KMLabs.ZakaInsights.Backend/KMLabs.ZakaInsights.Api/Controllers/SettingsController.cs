using KMLabs.ZakaInsights.Api.Models;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.DTOs.Settings;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using KMLabs.ZakaInsights.Agents.Interfaces;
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
    }
}
