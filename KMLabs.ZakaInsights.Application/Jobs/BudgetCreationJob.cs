using KMLabs.Notifications.Interfaces;
using KMLabs.Notifications.Models;
using KMLabs.Schedulling.Interfaces;
using KMLabs.Schedulling.Models;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Models.Budgets;
using KMLabs.ZakaInsights.Application.Templates.Emails;
using KMLabs.ZakaInsights.DataAccess.Auth.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace KMLabs.ZakaInsights.Application.Jobs
{
    public sealed class BudgetCreationJob : IScheduledJob
    {
        private readonly IBudgetPeriodAutomationService _budgetPeriodAutomationService;
        private readonly AuthDbContext _authDb;
        private readonly IEmailSender _emailSender;
        private readonly IRazorComponentRenderer _razorComponentRenderer;
        private readonly ILogger<BudgetCreationJob> _logger;

        public BudgetCreationJob(
            IBudgetPeriodAutomationService budgetPeriodAutomationService,
            AuthDbContext authDb,
            IEmailSender emailSender,
            IRazorComponentRenderer razorComponentRenderer,
            ILogger<BudgetCreationJob> logger)
        {
            _budgetPeriodAutomationService = budgetPeriodAutomationService;
            _authDb = authDb;
            _emailSender = emailSender;
            _razorComponentRenderer = razorComponentRenderer;
            _logger = logger;
        }

        public async Task<ScheduledJobResult> ExecuteAsync(CancellationToken cancellationToken)
        {
            try
            {
                var result = await _budgetPeriodAutomationService.CreateStartedBudgetPeriodsAsync(cancellationToken);
                if (result.CreatedAny)
                {
                    await NotifyUsersAsync(result.CreatedPeriods, cancellationToken);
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

        private async Task NotifyUsersAsync(
            IReadOnlyList<CreatedBudgetPeriod> createdPeriods,
            CancellationToken ct)
        {
            var userIds = createdPeriods
                .Select(period => period.UserId)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            var usersById = await _authDb.Users
                .AsNoTracking()
                .Where(user => userIds.Contains(user.Id))
                .ToDictionaryAsync(user => user.Id, StringComparer.OrdinalIgnoreCase, ct);

            foreach (var period in createdPeriods)
            {
                if (!usersById.TryGetValue(period.UserId, out var user))
                {
                    _logger.LogWarning("Budget period was created for user {UserId}, but the user account was not found for notification.", period.UserId);
                    continue;
                }

                var body = await _razorComponentRenderer.RenderAsync<BudgetPeriodCreated>(new Dictionary<string, object?>
                {
                    [nameof(BudgetPeriodCreated.Name)] = user.Name,
                    [nameof(BudgetPeriodCreated.FromDate)] = period.FromDate,
                    [nameof(BudgetPeriodCreated.ToDate)] = period.ToDate,
                    [nameof(BudgetPeriodCreated.BudgetCount)] = period.BudgetCount
                });
                var message = new EmailMessage(
                    user.Email,
                    user.Name,
                    "Your budget period is ready",
                    body);

                await _emailSender.SendAsync(message, ct);
            }
        }
    }
}
