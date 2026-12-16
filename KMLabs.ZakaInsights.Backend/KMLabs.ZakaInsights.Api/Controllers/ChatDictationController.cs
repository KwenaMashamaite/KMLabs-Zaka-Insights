using KMLabs.ZakaInsights.Agents.Interfaces;
using KMLabs.ZakaInsights.Agents.Services;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.DTOs.Agent;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Buffers;
using System.Security.Cryptography;

namespace KMLabs.ZakaInsights.Api.Controllers;

/// <summary>Transcribes a bounded, temporary recording for the authenticated Financial Chat composer.</summary>
[ApiController]
[Authorize]
[Route("api/agent/transcriptions")]
public sealed class ChatDictationController : ControllerBase
{
    private readonly IChatDictationProvider _provider;
    private readonly ILogger<ChatDictationController> _logger;

    /// <summary>Creates an authenticated, chat-only transcription endpoint.</summary>
    /// <param name="provider">The configured transcription provider.</param>
    /// <param name="logger">Records sanitized provider diagnostics.</param>
    public ChatDictationController(IChatDictationProvider provider, ILogger<ChatDictationController> logger)
    {
        _provider = provider;
        _logger = logger;
    }

    /// <summary>Gets recording capability and supported maximum duration.</summary>
    /// <param name="settings">The signed-in user's dictation preference service.</param>
    /// <param name="ct">Stops the settings lookup when cancelled.</param>
    /// <returns>The client-facing recording capability, without provider details.</returns>
    [HttpGet("capabilities")]
    public async Task<ActionResult<ChatDictationCapabilities>> GetCapabilities(
        [FromServices] IUserSettingsService settings, CancellationToken ct)
    {
        var available = _provider.IsAvailable;
        var autoSend = available && await settings.IsChatDictationAutoSendEnabledAsync(ct);
        return Ok(new ChatDictationCapabilities(available, ChatDictationWav.MaximumSeconds, autoSend));
    }

    /// <summary>Validates and transcribes a WAV request without writing the audio to disk.</summary>
    /// <param name="ct">Cancels the upload and provider processing when the caller stops.</param>
    /// <returns>Editable speech text or a clear, safe validation or availability failure.</returns>
    [HttpPost]
    [Consumes("audio/wav")]
    [RequestSizeLimit(ChatDictationWav.MaximumBytes)]
    public async Task<ActionResult<ChatDictationResult>> Transcribe(CancellationToken ct)
    {
        if (!_provider.IsAvailable)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        if (Request.ContentLength > ChatDictationWav.MaximumBytes)
        {
            return StatusCode(StatusCodes.Status413PayloadTooLarge);
        }

        var buffer = ArrayPool<byte>.Shared.Rent(16_384);
        using var audio = new MemoryStream();
        try
        {
            int read;
            while ((read = await Request.Body.ReadAsync(buffer.AsMemory(), ct)) > 0)
            {
                if (audio.Length + read > ChatDictationWav.MaximumBytes)
                {
                    return StatusCode(StatusCodes.Status413PayloadTooLarge);
                }

                await audio.WriteAsync(buffer.AsMemory(0, read), ct);
            }

            if (!ChatDictationWav.IsValid(audio.GetBuffer().AsSpan(0, (int)audio.Length)))
            {
                return BadRequest(new { message = "Record between a quarter of a second and one minute of supported audio." });
            }

            audio.Position = 0;
            string text;
            try
            {
                text = await _provider.TranscribeAsync(audio, ct);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception failure)
            {
                _logger.LogWarning("Chat dictation failed. FailureType={FailureType}", failure.GetType().Name);
                return StatusCode(StatusCodes.Status502BadGateway);
            }

            if (string.IsNullOrWhiteSpace(text))
            {
                return UnprocessableEntity(new { message = "No speech was detected. Try recording again." });
            }

            return Ok(new ChatDictationResult(text));
        }
        finally
        {
            CryptographicOperations.ZeroMemory(audio.GetBuffer());
            ArrayPool<byte>.Shared.Return(buffer, clearArray: true);
        }
    }
}
