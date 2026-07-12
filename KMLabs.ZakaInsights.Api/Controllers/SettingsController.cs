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

        /// <summary>
        /// Creates a new settings controller.
        /// </summary>
        /// <param name="userSettingsService">The service that manages user settings.</param>
        public SettingsController(IUserSettingsService userSettingsService)
        {
            _userSettingsService = userSettingsService;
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
            var settings = await _userSettingsService.UpdateFinancialSettingsAsync(request, ct);
            var result = ApiResponse<FinancialSettings>.SuccessResponse(
                "Financial settings updated successfully.",
                settings);

            return Ok(result);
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
