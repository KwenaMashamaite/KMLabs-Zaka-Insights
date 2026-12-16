using System.Text.Json;

namespace KMLabs.ZakaInsights.Agents.Models;

/// <summary>
/// Carries an explicit, safe status and retrieved financial data only on a successful read.
/// </summary>
/// <param name="Status">The financial read outcome.</param>
/// <param name="Data">Verified data returned by the owning service, when available.</param>
public sealed record FinancialToolOutcome(string Status, JsonElement? Data = null);
