namespace KMLabs.ZakaInsights.Agents.Models;

/// <summary>Tracks the current revision of a persistent session's independent context checkpoint.</summary>
/// <param name="Revision">The checkpoint revision used for compare-and-set updates.</param>
/// <param name="Checkpoint">The optional recap belonging to this session.</param>
public sealed record ChatContextCheckpointState(long Revision, ChatContextCheckpoint? Checkpoint);
