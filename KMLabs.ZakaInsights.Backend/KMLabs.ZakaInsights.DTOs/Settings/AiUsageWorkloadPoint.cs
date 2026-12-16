namespace KMLabs.ZakaInsights.DTOs.Settings;

/// <summary>Aggregated, content-free local assistant usage by workload.</summary>
/// <param name="Provider">The configured provider key.</param>
/// <param name="Model">The model identifier reported for the count.</param>
/// <param name="Workload">The app component that made the provider calls.</param>
/// <param name="Requests">The number of completed provider calls.</param>
/// <param name="RequestsWithUsage">The completed calls that included token counts.</param>
/// <param name="InputTokens">The input token count reported by the provider.</param>
/// <param name="OutputTokens">The output token count reported by the provider.</param>
public sealed record AiUsageWorkloadPoint(string Provider, string Model, string Workload, long Requests, long RequestsWithUsage, long InputTokens, long OutputTokens);
