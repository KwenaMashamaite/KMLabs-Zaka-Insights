namespace KMLabs.ZakaInsights.DTOs.Settings;

/// <summary>Describes a context strategy that can be selected on this host.</summary>
/// <param name="Key">The stable strategy key.</param>
/// <param name="Label">The customer-facing label.</param>
/// <param name="Description">An explanation of the context the model receives.</param>
public sealed record ChatContextStrategyOption(string Key, string Label, string Description);
