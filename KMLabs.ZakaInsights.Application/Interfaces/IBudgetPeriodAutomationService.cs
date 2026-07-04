using KMLabs.ZakaInsights.Application.Models.Budgets;

namespace KMLabs.ZakaInsights.Application.Interfaces
{
    public interface IBudgetPeriodAutomationService
    {
        Task<BudgetPeriodCreationResult> CreateStartedBudgetPeriodsAsync(CancellationToken ct = default);
    }
}
