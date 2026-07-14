using KMLabs.Schedulling.Interfaces;
using KMLabs.Schedulling.Models;
using KMLabs.ZakaInsights.Application.Interfaces;
using Microsoft.Extensions.Logging;

namespace KMLabs.ZakaInsights.Application.Jobs
{
    /// <summary>
    /// Sends due payslip and budget setup reminders.
    /// </summary>
    public sealed class PaySlipUploadReminderJob : IScheduledJob
    {
        private readonly IPaySlipUploadReminderService _reminderService;
        private readonly ILogger<PaySlipUploadReminderJob> _logger;

        /// <summary>
        /// Creates a new payslip upload reminder job.
        /// </summary>
        /// <param name="reminderService">The reminder dispatcher service.</param>
        /// <param name="logger">The logger used for job diagnostics.</param>
        public PaySlipUploadReminderJob(
            IPaySlipUploadReminderService reminderService,
            ILogger<PaySlipUploadReminderJob> logger)
        {
            _reminderService = reminderService;
            _logger = logger;
        }

        /// <inheritdoc />
        public async Task<ScheduledJobResult> ExecuteAsync(CancellationToken cancellationToken)
        {
            try
            {
                var sentCount = await _reminderService.SendDueRemindersAsync(cancellationToken);
                _logger.LogInformation(
                    "Payslip upload reminder check completed with {SentCount} reminder(s) sent.",
                    sentCount);
                return ScheduledJobResult.Complete;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Payslip upload reminder check failed.");
                return ScheduledJobResult.Incomplete;
            }
        }
    }
}
