using KMLabs.Schedulling.Interfaces;
using KMLabs.Schedulling.Models;
using KMLabs.ZakaInsights.Application.Interfaces;
using Microsoft.Extensions.Logging;

namespace KMLabs.ZakaInsights.Application.Jobs
{
    /// <summary>
    /// Delivers the latest completed budget period document to users.
    /// </summary>
    public sealed class BudgetDocumentDeliveryJob : IScheduledJob
    {
        private readonly IBudgetDocumentDeliveryService _deliveryService;
        private readonly ILogger<BudgetDocumentDeliveryJob> _logger;

        /// <summary>
        /// Creates a new budget document delivery job.
        /// </summary>
        public BudgetDocumentDeliveryJob(
            IBudgetDocumentDeliveryService deliveryService,
            ILogger<BudgetDocumentDeliveryJob> logger)
        {
            _deliveryService = deliveryService;
            _logger = logger;
        }

        /// <inheritdoc />
        public async Task<ScheduledJobResult> ExecuteAsync(CancellationToken cancellationToken)
        {
            try
            {
                var deliveredCount = await _deliveryService.DeliverLatestClosedPeriodsAsync(cancellationToken);
                _logger.LogInformation(
                    "Monthly budget document delivery completed with {DeliveredCount} document(s) sent.",
                    deliveredCount);
                return ScheduledJobResult.Complete;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Monthly budget document delivery failed.");
                return ScheduledJobResult.Incomplete;
            }
        }
    }
}
