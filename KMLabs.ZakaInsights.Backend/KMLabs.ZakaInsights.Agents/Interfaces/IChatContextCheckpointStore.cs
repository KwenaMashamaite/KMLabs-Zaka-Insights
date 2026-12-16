using KMLabs.ZakaInsights.Agents.Models;

namespace KMLabs.ZakaInsights.Agents.Interfaces;

/// <summary>Stores optional model context separately from canonical history and visible transcripts.</summary>
public interface IChatContextCheckpointStore
{
    /// <summary>Gets whether this deployment persists the user's conversation context.</summary>
    bool IsPersistent { get; }

    /// <summary>Reads the current recap revision for the specified owned conversation.</summary>
    /// <param name="ownerUserId">The authenticated conversation owner.</param>
    /// <param name="sessionId">The opaque owned conversation ID.</param>
    /// <param name="ct">Stops the storage request when cancelled.</param>
    /// <returns>The checkpoint state, or null when the conversation is no longer available.</returns>
    Task<ChatContextCheckpointState?> ReadAsync(string ownerUserId, string sessionId, CancellationToken ct);

    /// <summary>Replaces the recap only if the owned conversation and its previous revision still match.</summary>
    /// <param name="ownerUserId">The authenticated conversation owner.</param>
    /// <param name="sessionId">The opaque owned conversation ID.</param>
    /// <param name="expectedRevision">The last authorized checkpoint revision.</param>
    /// <param name="checkpoint">The bounded recap to persist.</param>
    /// <param name="ct">Stops the storage request when cancelled.</param>
    /// <returns>Whether the checkpoint was updated without a conflict or deletion.</returns>
    Task<bool> TrySaveAsync(string ownerUserId, string sessionId, long expectedRevision, ChatContextCheckpoint checkpoint, CancellationToken ct);
}
