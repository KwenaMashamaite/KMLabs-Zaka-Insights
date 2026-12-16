namespace KMLabs.ZakaInsights.Agents.Models;

/// <summary>Renames one imported account.</summary>
/// <param name="Target">The exact account selection.</param>
/// <param name="Name">The new display name.</param>
public sealed record ChatRenameAccountRequest(ChatAccountTarget Target, string Name);
