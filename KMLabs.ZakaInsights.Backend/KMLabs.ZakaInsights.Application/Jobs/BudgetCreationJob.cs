using KMLabs.Schedulling.Interfaces;
using KMLabs.Schedulling.Models;
using KMLabs.ZakaInsights.Application.Interfaces;
using Microsoft.Extensions.Logging;

namespace KMLabs.ZakaInsights.Application.Jobs
{
    public sealed class BudgetCreationJob : IScheduledJob
    {
        private readonly IBudgetPeriodAutomationService _budgetPeriodAutomationService;
        private readonly IBudgetPeriodNotificationService _budgetPeriodNotificationService;
        private readonly ILogger<BudgetCreationJob> _logger;

        public BudgetCreationJob(
            IBudgetPeriodAutomationService budgetPeriodAutomationService,
            IBudgetPeriodNotificationService budgetPeriodNotificationService,
            ILogger<BudgetCreationJob> logger)
        {
            _budgetPeriodAutomationService = budgetPeriodAutomationService;
            _budgetPeriodNotificationService = budgetPeriodNotificationService;
            _logger = logger;
        }

        public async Task<ScheduledJobResult> ExecuteAsync(CancellationToken cancellationToken)
        {
            try
            {
                var result = await _budgetPeriodAutomationService.CreateStartedBudgetPeriodsAsync(cancellationToken);
                if (result.CreatedAny)
                {
                    await _budgetPeriodNotificationService.NotifyBudgetPeriodsCreatedAsync(
                        result.CreatedPeriods,
                        cancellationToken);
                    return ScheduledJobResult.Complete;
                }

                if (result.ActiveSalaryPeriodExists)
                {
                    _logger.LogInformation("Budget creation job found active budget periods already created.");
                    return ScheduledJobResult.Complete;
                }

                _logger.LogWarning("Budget creation job found no active salary period to create. It will retry if conditional retry is enabled.");
                return ScheduledJobResult.Incomplete;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Budget creation job could not create the active budget period.");
                return ScheduledJobResult.Incomplete;
            }
        }
    }
}
