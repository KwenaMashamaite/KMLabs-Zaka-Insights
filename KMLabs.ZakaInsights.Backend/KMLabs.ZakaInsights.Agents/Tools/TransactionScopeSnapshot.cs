using KMLabs.ZakaInsights.DTOs.Financial;

namespace KMLabs.ZakaInsights.Agents.Tools;

/// <summary>Private read-only state for the exact transaction and its same-account split family.</summary>
/// <param name="Provider">The recognized bank provider.</param>
/// <param name="Record">The exact owned transaction or split child.</param>
/// <param name="Family">The owned parent and split children, deterministically ordered by ID.</param>
internal sealed record TransactionScopeSnapshot(string Provider, ZInTransaction Record, IReadOnlyList<ZInTransaction> Family);
