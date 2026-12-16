namespace KMLabs.ZakaInsights.DTOs.Settings;

/// <summary>Provider-reported completion usage within the exact configured billing scope.</summary>
/// <param name="Model">The model identifier reported for the count.</param>
/// <param name="Requests">The number of completed provider calls.</param>
/// <param name="InputTokens">The input token count reported by the provider.</param>
/// <param name="OutputTokens">The output token count reported by the provider.</param>
public sealed record AiUsageProviderModel(string Model, long Requests, long InputTokens, long OutputTokens);
