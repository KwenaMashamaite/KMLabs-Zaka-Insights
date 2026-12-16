namespace KMLabs.ZakaInsights.Agents.Models;

/// <summary>Contains a bounded historical recap and the digest of the source excerpts it represents.</summary>
/// <param name="SourceDigest">Identifies the exact inputs used for this recap without exposing them.</param>
/// <param name="TokenBudget">The budget used to construct the recap.</param>
/// <param name="Summary">The model-facing recap, never a customer-visible transcript entry.</param>
public sealed record ChatContextCheckpoint(string SourceDigest, long TokenBudget, string Summary);
