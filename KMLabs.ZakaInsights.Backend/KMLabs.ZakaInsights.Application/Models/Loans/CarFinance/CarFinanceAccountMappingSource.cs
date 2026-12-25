using KMLabs.ZakaInsights.DataAccess.Loans.CarFinance.Entities;

namespace KMLabs.ZakaInsights.Application.Models.Loans.CarFinance;

/// <summary>The current statement belonging to a finance agreement.</summary>
internal sealed record CarFinanceAccountMappingSource(CarFinanceAccount Account, CarFinanceStatement LatestStatement);
