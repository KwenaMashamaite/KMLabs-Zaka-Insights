using KMLabs.ZakaInsights.Agents.Services;
using KMLabs.ZakaInsights.Api.Auth;
using KMLabs.ZakaInsights.Api.Models;
using KMLabs.ZakaInsights.DTOs.Settings;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KMLabs.ZakaInsights.Api.Controllers;

/// <summary>Returns billing and workload telemetry only to an explicitly provisioned SuperAdmin session.</summary>
[ApiController]
[Route("api/admin/financial-chat/usage")]
[Authorize(Policy = AuthorizationPolicies.SuperAdminSession)]
public sealed class AiUsageController(AiUsageDashboardService service) : ControllerBase
{
    /// <summary>Gets a bounded UTC provider and application usage report.</summary>
    [HttpGet]
    public async Task<IActionResult> Get([FromQuery] int days = 30, CancellationToken ct = default)
    {
        if (days is < 1 or > 31)
        {
            return BadRequest(ApiResponse<AiUsageDashboard>.ErrorResponse("Choose between 1 and 31 days."));
        }

        return Ok(ApiResponse<AiUsageDashboard>.SuccessResponse("Assistant usage retrieved.", await service.GetAsync(days, ct)));
    }
}
