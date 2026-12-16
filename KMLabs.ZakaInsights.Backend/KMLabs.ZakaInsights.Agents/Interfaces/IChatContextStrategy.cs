using KMLabs.ZakaInsights.Agents.Models;
using KMLabs.ZakaInsights.DTOs.Settings;
using Microsoft.Extensions.AI;

namespace KMLabs.ZakaInsights.Agents.Interfaces;

/// <summary>Selects a temporary model-facing view of owned conversation history.</summary>
public interface IChatContextStrategy
{
    /// <summary>Gets the stable strategy metadata available to the settings UI.</summary>
    ChatContextStrategyOption Option { get; }

    /// <summary>Reduces the history without modifying the canonical transcript.</summary>
    /// <param name="selection">The current session, history, and available budget.</param>
    /// <param name="ct">Stops selection when cancellation is requested.</param>
    /// <returns>Messages in the original chronological sequence.</returns>
    ValueTask<IReadOnlyList<ChatMessage>> SelectAsync(ChatContextSelection selection, CancellationToken ct);
}
