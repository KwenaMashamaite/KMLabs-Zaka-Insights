using KMLabs.ZakaInsights.Api.Models;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.DTOs.Settings;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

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

        /// <summary>
        /// Creates a new settings controller.
        /// </summary>
        /// <param name="userSettingsService">The service that manages user settings.</param>
        /// <param name="budgetDocumentDeliverySettingsService">The service that manages automated budget report delivery settings.</param>
        /// <param name="paySlipUploadReminderSettingsService">The service that manages payslip and budget setup reminder settings.</param>
        public SettingsController(
            IUserSettingsService userSettingsService,
            IBudgetDocumentDeliverySettingsService budgetDocumentDeliverySettingsService,
            IPaySlipUploadReminderSettingsService paySlipUploadReminderSettingsService)
        {
            _userSettingsService = userSettingsService;
            _budgetDocumentDeliverySettingsService = budgetDocumentDeliverySettingsService;
            _paySlipUploadReminderSettingsService = paySlipUploadReminderSettingsService;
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
