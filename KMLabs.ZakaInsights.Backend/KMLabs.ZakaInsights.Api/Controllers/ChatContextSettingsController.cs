using KMLabs.ZakaInsights.Agents.Services;
using KMLabs.ZakaInsights.Api.Models;
using KMLabs.ZakaInsights.DTOs.Settings;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KMLabs.ZakaInsights.Api.Controllers;

/// <summary>Gets and updates the signed-in account's model-facing Financial Chat context preference.</summary>
[ApiController]
[Authorize]
[Route("api/settings/ai/context")]
public sealed class ChatContextSettingsController : ControllerBase
{
    private readonly ChatContextManager _context;

    /// <summary>Creates a controller with the authenticated context preference service.</summary>
    /// <param name="context">Resolves administrator policy and the account selection.</param>
    public ChatContextSettingsController(ChatContextManager context)
    {
        _context = context;
    }

    /// <summary>Gets the available, selected and effective context settings.</summary>
    /// <param name="ct">Stops the settings query when cancelled.</param>
    /// <returns>The authoritative settings envelope.</returns>
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken ct)
    {
        var settings = await _context.GetAsync(ct);
        return Ok(ApiResponse<ChatContextSettings>.SuccessResponse("Chat context settings retrieved.", settings));
    }

    /// <summary>Sets a strategy available to the authenticated account.</summary>
    /// <param name="request">The user-selected strategy key.</param>
    /// <param name="ct">Stops the update when cancelled.</param>
    /// <returns>Saved settings, or a validation error when host policy rejects the selection.</returns>
    [HttpPut]
    public async Task<IActionResult> Update([FromBody] UpdateChatContextSettingsRequest request, CancellationToken ct)
    {
        var settings = await _context.TrySaveAsync(request.StrategyKey, ct);
        if (settings is null)
        {
            return BadRequest(ApiResponse<ChatContextSettings>.ErrorResponse("Choose an available chat context strategy."));
        }

        return Ok(ApiResponse<ChatContextSettings>.SuccessResponse("Chat context settings updated.", settings));
    }
}
