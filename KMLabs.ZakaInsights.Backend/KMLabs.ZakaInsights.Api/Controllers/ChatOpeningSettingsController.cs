using KMLabs.ZakaInsights.Agents.Interfaces;
using KMLabs.ZakaInsights.Api.Models;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.DTOs.Settings;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KMLabs.ZakaInsights.Api.Controllers;

/// <summary>Provides the signed-in account's preference for opening Financial Chat.</summary>
[ApiController]
[Authorize]
[Route("api/settings/ai/opening")]
public sealed class ChatOpeningSettingsController : ControllerBase
{
    private readonly IUserSettingsService _settings;
    private readonly IChatHistoryService _history;

    /// <summary>Creates a controller for the account's opening preference.</summary>
    /// <param name="settings">The authenticated user's settings service.</param>
    /// <param name="history">The current host's conversation history service.</param>
    public ChatOpeningSettingsController(IUserSettingsService settings, IChatHistoryService history)
    {
        _settings = settings;
        _history = history;
    }

    /// <summary>Gets the saved choice and whether retained conversations are available.</summary>
    /// <param name="ct">Cancels the settings lookup.</param>
    /// <returns>The account's preference without changing it.</returns>
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken ct)
    {
        var selected = await _settings.GetOpenLastChatAsync(ct);
        var mode = selected switch
        {
            true => ChatOpeningSettings.LastChat,
            false => ChatOpeningSettings.NewChat,
            _ => ChatOpeningSettings.AppDefault
        };
        return Ok(ApiResponse<ChatOpeningSettings>.SuccessResponse("Chat opening preference retrieved.",
            new(mode, _history.PersistentStorageEnabled)));
    }

    /// <summary>Saves the signed-in user's explicit choice for opening Financial Chat.</summary>
    /// <param name="request">The new chat or last chat selection.</param>
    /// <param name="ct">Cancels the settings update.</param>
    /// <returns>The saved settings, or a validation error for an unsupported mode.</returns>
    [HttpPut]
    public async Task<IActionResult> Update([FromBody] UpdateChatOpeningSettingsRequest request, CancellationToken ct)
    {
        if (request.Mode is not (ChatOpeningSettings.NewChat or ChatOpeningSettings.LastChat))
        {
            return BadRequest(ApiResponse<ChatOpeningSettings>.ErrorResponse("Choose New chat or My last chat."));
        }

        await _settings.UpdateOpenLastChatAsync(request.Mode == ChatOpeningSettings.LastChat, ct);
        return Ok(ApiResponse<ChatOpeningSettings>.SuccessResponse("Chat opening preference updated.",
            new(request.Mode, _history.PersistentStorageEnabled)));
    }
}
