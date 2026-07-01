using KMLabs.ZakaInsights.Api.Models;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.DTOs.Settings;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KMLabs.ZakaInsights.Api.Controllers
{
    [ApiController]
    [Route("api/settings")]
    [Authorize]
    public sealed class SettingsController : ControllerBase
    {
        private readonly IUserSettingsService _userSettingsService;

        public SettingsController(IUserSettingsService userSettingsService)
        {
            _userSettingsService = userSettingsService;
        }

        [HttpGet("financial")]
        public async Task<IActionResult> GetFinancialSettings(CancellationToken ct)
        {
            var settings = await _userSettingsService.GetFinancialSettingsAsync(ct);
            var result = ApiResponse<FinancialSettings>.SuccessResponse(
                "Financial settings retrieved successfully.",
                settings);

            return Ok(result);
        }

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
    }
}
