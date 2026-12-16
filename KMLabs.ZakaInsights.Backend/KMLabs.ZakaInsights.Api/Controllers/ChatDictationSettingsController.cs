using KMLabs.ZakaInsights.Agents.Interfaces;
using KMLabs.ZakaInsights.Api.Models;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.DTOs.Settings;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KMLabs.ZakaInsights.Api.Controllers;

/// <summary>Manages the signed-in account's Financial Chat behavior after voice input.</summary>
[ApiController]
[Authorize]
[Route("api/settings/ai/dictation")]
public sealed class ChatDictationSettingsController : ControllerBase
{
    private readonly IUserSettingsService _settings;
    private readonly IChatDictationProvider _provider;

    /// <summary>Creates the dictation preference endpoint.</summary>
    /// <param name="settings">The authenticated user's preference service.</param>
    /// <param name="provider">The host's current dictation capability.</param>
    public ChatDictationSettingsController(IUserSettingsService settings, IChatDictationProvider provider)
    {
        _settings = settings;
        _provider = provider;
    }

    /// <summary>Gets the saved preference and host availability.</summary>
    /// <param name="ct">Cancels the settings lookup.</param>
    /// <returns>The account's existing preference without changing it.</returns>
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken ct)
    {
        var enabled = _provider.IsAvailable;
        var autoSend = await _settings.IsChatDictationAutoSendEnabledAsync(ct);
        var mode = autoSend ? ChatDictationSettings.Send : ChatDictationSettings.Review;
        return Ok(ApiResponse<ChatDictationSettings>.SuccessResponse("Dictation preference retrieved.", new(enabled, mode)));
    }

    /// <summary>Updates the selected behavior for subsequent recordings.</summary>
    /// <param name="request">The supported review or send mode.</param>
    /// <param name="ct">Cancels the settings update.</param>
    /// <returns>The updated settings or a response explaining why the change was rejected.</returns>
    [HttpPut]
    public async Task<IActionResult> Update([FromBody] UpdateChatDictationSettingsRequest request, CancellationToken ct)
    {
        if (!_provider.IsAvailable)
        {
            return BadRequest(ApiResponse<ChatDictationSettings>.ErrorResponse("Dictation is unavailable. The preference is unchanged."));
        }

        if (request.Mode is not (ChatDictationSettings.Review or ChatDictationSettings.Send))
        {
            return BadRequest(ApiResponse<ChatDictationSettings>.ErrorResponse("Choose a supported voice input behavior."));
        }

        await _settings.UpdateChatDictationAutoSendAsync(request.Mode == ChatDictationSettings.Send, ct);
        return Ok(ApiResponse<ChatDictationSettings>.SuccessResponse("Dictation preference updated.", new(true, request.Mode)));
    }
}
