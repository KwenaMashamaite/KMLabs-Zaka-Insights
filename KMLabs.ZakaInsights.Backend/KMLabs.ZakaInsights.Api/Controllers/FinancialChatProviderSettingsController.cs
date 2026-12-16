using KMLabs.ZakaInsights.Agents.Services;
using KMLabs.ZakaInsights.Api.Auth;
using KMLabs.ZakaInsights.Api.Models;
using KMLabs.ZakaInsights.DTOs.Settings;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KMLabs.ZakaInsights.Api.Controllers;

/// <summary>Manages non-secret provider selection for interactive Financial Chat.</summary>
[ApiController]
[Route("api/admin/financial-chat/provider")]
[Authorize(Policy = AuthorizationPolicies.SuperAdminSession)]
public sealed class FinancialChatProviderSettingsController(FinancialChatProviderSettingsService service) : ControllerBase
{
    /// <summary>Gets the current effective values and the allowed selections.</summary>
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken ct) =>
        Ok(ApiResponse<FinancialChatProviderSettings>.SuccessResponse("Provider settings retrieved.", await service.GetAsync(ct)));

    /// <summary>Validates and updates the override, or follows the host default when all values are null.</summary>
    [HttpPut]
    public async Task<IActionResult> Put([FromBody] FinancialChatProviderChoice request, CancellationToken ct)
    {
        var saved = await service.SaveAsync(request, ct);
        return saved is null
            ? BadRequest(ApiResponse<FinancialChatProviderSettings>.ErrorResponse("Choose a supported provider, model and reasoning combination."))
            : Ok(ApiResponse<FinancialChatProviderSettings>.SuccessResponse("Provider settings saved.", saved));
    }
}
