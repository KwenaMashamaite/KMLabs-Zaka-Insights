using KMLabs.ZakaInsights.DataAccess.Loans.CarFinance.Entities;

namespace KMLabs.ZakaInsights.Application.Models.Loans.CarFinance;

/// <summary>The current statement belonging to a finance agreement.</summary>
/// <param name="Account">The finance agreement to which this statement belongs.</param>
/// <param name="LatestStatement">The latest statement snapshot, ordered by statement period end and issue date.</param>
internal sealed record CarFinanceAccountMappingSource(CarFinanceAccount Account, CarFinanceStatement LatestStatement);
