using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Security;
using KMLabs.ZakaInsights.Application.Templates.Emails;
using KMLabs.ZakaInsights.DataAccess.Auth.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using KMLabs.ZakaInsights.Application.Models;
using KMLabs.ZakaInsights.DataAccess.Auth.Entities;
using KMLabs.ZakaInsights.DTOs.Documents;

namespace KMLabs.ZakaInsights.Application.Services
{
    /// <summary>
    /// Generates and emails budget reports for manual requests and due automated delivery schedules.
    /// </summary>
    public sealed class BudgetDocumentDeliveryService : IBudgetDocumentDeliveryService
    {
        private readonly AuthDbContext _authDb;
        private readonly IUserExecutionContext _userExecutionContext;
        private readonly ICurrentUserContext _currentUserContext;
        private readonly IDocumentGenerationService _documentGenerationService;
        private readonly IBudgetService _budgetService;
        private readonly BudgetDocumentDeliveryDefaults _deliveryDefaults;
        private readonly IBudgetDocumentEmailSender _emailSender;
        private readonly IRazorComponentRenderer _razorComponentRenderer;
        private readonly ILogger<BudgetDocumentDeliveryService> _logger;

        /// <summary>
        /// Creates a new budget document delivery service.
        /// </summary>
        /// <param name="authDb">The authentication data context that provides users and delivery preferences.</param>
        /// <param name="userExecutionContext">The execution context used to process each user's financial data.</param>
        /// <param name="currentUserContext">The signed-in user context used for manual delivery.</param>
        /// <param name="documentGenerationService">The service that generates protected budget reports.</param>
        /// <param name="budgetService">The service that provides budget-period boundaries.</param>
        /// <param name="deliveryDefaults">The configured fallback delivery schedule.</param>
        /// <param name="emailSender">The service that sends generated reports by email.</param>
        /// <param name="razorComponentRenderer">The renderer used to create the customer email body.</param>
        /// <param name="logger">The logger used for delivery diagnostics.</param>
        public BudgetDocumentDeliveryService(
            AuthDbContext authDb,
            IUserExecutionContext userExecutionContext,
            ICurrentUserContext currentUserContext,
            IDocumentGenerationService documentGenerationService,
            IBudgetService budgetService,
            BudgetDocumentDeliveryDefaults deliveryDefaults,
            IBudgetDocumentEmailSender emailSender,
            IRazorComponentRenderer razorComponentRenderer,
            ILogger<BudgetDocumentDeliveryService> logger)
        {
            _authDb = authDb;
            _userExecutionContext = userExecutionContext;
            _currentUserContext = currentUserContext;
            _documentGenerationService = documentGenerationService;
            _budgetService = budgetService;
            _deliveryDefaults = deliveryDefaults;
            _emailSender = emailSender;
            _razorComponentRenderer = razorComponentRenderer;
            _logger = logger;
        }

        /// <inheritdoc />
        public async Task DeliverAsync(
            string documentId,
            CancellationToken ct = default)
        {
            var user = await _authDb.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(item => item.Id == _currentUserContext.UserId, ct)
                ?? throw new InvalidOperationException("The registered user account was not found.");
            var documentInfo = (await _documentGenerationService.GetAvailableDocumentsAsync(ct))
                .FirstOrDefault(document => document.Id == documentId)
                ?? throw new KeyNotFoundException("The requested document was not found.");

            await DeliverAsync(
                user.Email,
                user.Name,
                documentInfo,
                false,
                ct);
        }

        /// <inheritdoc />
        public async Task DeliverFinalizedAsync(int budgetId, CancellationToken ct = default)
        {
            var user = await _authDb.Users
                .AsNoTracking()
                .Include(item => item.Settings)
                .FirstOrDefaultAsync(item => item.Id == _currentUserContext.UserId, ct)
                ?? throw new InvalidOperationException("The registered user account was not found.");
            var budget = (await _budgetService.GetBudgetsAsync(ct))
                .SingleOrDefault(item => item.Id == budgetId && item.IsFinalized)
                ?? throw new KeyNotFoundException("The finalized budget was not found.");

            var document = await _documentGenerationService.GenerateFinalizedAsync(budget.Id, ct);

            if (user.Settings?.GeneratedReportEmailsEnabled == false)
            {
                _logger.LogInformation(
                    "Generated a finalized budget report for user {UserId} without sending email because generated report emails are disabled.",
                    user.Id);
                return;
            }

            await SendAsync(
                user.Email,
                user.Name,
                budget.PeriodStartDate,
                budget.PeriodEndDate,
                [document],
                ct);
        }

        /// <inheritdoc />
        public async Task<int> DeliverLatestClosedPeriodsAsync(CancellationToken ct = default)
        {
            var users = await _authDb.Users
                .Include(user => user.Settings)
                .Where(user => user.EmailVerified &&
                    (user.Settings == null || user.Settings.GeneratedReportEmailsEnabled))
                .OrderBy(user => user.Id)
                .ToListAsync(ct);
            var deliveredCount = 0;

            foreach (var user in users)
            {
                ct.ThrowIfCancellationRequested();

                try
                {
                    using var userScope = _userExecutionContext.BeginScope(user.Id);
                    var availableDocuments = await _documentGenerationService.GetDeliverableDocumentsAsync(ct);
                    var documentInfo = availableDocuments
                        .Where(document => document.PeriodEnd.Date < DateTime.Today &&
                            (user.Settings?.LastBudgetDocumentDeliveredPeriodEnd is null ||
                                document.PeriodEnd > user.Settings.LastBudgetDocumentDeliveredPeriodEnd.Value))
                        .OrderByDescending(document => document.PeriodEnd)
                        .FirstOrDefault();

                    if (documentInfo == null)
                    {
                        _logger.LogInformation(
                            "No closed budget period document was available for user {UserId}.",
                            user.Id);
                        continue;
                    }

                    var localNow = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, _deliveryDefaults.TimeZone);
                    var periods = await _budgetService.GetBudgetsAsync(ct);
                    var nextPeriodEnd = periods
                        .Where(period => period.PeriodEndDate > documentInfo.PeriodEnd)
                        .OrderBy(period => period.PeriodEndDate)
                        .Select(period => (DateTime?)period.PeriodEndDate)
                        .FirstOrDefault();
                    var dayOfMonth = user.Settings?.BudgetDocumentDeliveryDayOfMonth ?? _deliveryDefaults.DayOfMonth;
                    var runAt = user.Settings?.BudgetDocumentDeliveryTime ?? _deliveryDefaults.RunAt;
                    var deliveryAt = BudgetDocumentDeliverySchedule.FindOccurrence(
                        documentInfo.PeriodEnd,
                        nextPeriodEnd,
                        dayOfMonth,
                        runAt);

                    if (!deliveryAt.HasValue || localNow < deliveryAt.Value ||
                        (nextPeriodEnd.HasValue && localNow >= nextPeriodEnd.Value.Date))
                        continue;

                    await DeliverAsync(user.Email, user.Name, documentInfo, true, ct);
                    if (user.Settings == null)
                    {
                        user.Settings = new UserSettings { UserId = user.Id };
                        _authDb.UserSettings.Add(user.Settings);
                    }
                    user.Settings.LastBudgetDocumentDeliveredPeriodEnd = DateTime.SpecifyKind(
                        documentInfo.PeriodEnd.Date,
                        DateTimeKind.Utc);
                    user.Settings.UpdatedAt = DateTime.UtcNow;
                    await _authDb.SaveChangesAsync(ct);
                    deliveredCount++;
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    _logger.LogError(
                        ex,
                        "The budget document could not be delivered for user {UserId}.",
                        user.Id);
                }
            }

            return deliveredCount;
        }

        private async Task DeliverAsync(
            string email,
            string name,
            GeneratedDocumentInfo documentInfo,
            bool automated,
            CancellationToken ct)
        {
            var document = automated
                ? await _documentGenerationService.GenerateDeliverableAsync(documentInfo.Id, ct)
                : await _documentGenerationService.GenerateAsync(documentInfo.Id, ct);

            await SendAsync(
                email,
                name,
                documentInfo.PeriodStart,
                documentInfo.PeriodEnd,
                [document],
                ct);
        }

        private async Task SendAsync(
            string email,
            string name,
            DateTime periodStart,
            DateTime periodEnd,
            IReadOnlyCollection<GeneratedDocument> documents,
            CancellationToken ct)
        {
            var body = await _razorComponentRenderer.RenderAsync<BudgetDocumentReady>(
                new Dictionary<string, object?>
                {
                    [nameof(BudgetDocumentReady.Name)] = name,
                    [nameof(BudgetDocumentReady.PeriodStart)] = periodStart,
                    [nameof(BudgetDocumentReady.PeriodEnd)] = periodEnd
                });
            await _emailSender.SendAsync(
                email,
                name,
                $"Your budget report for {periodEnd:MMMM yyyy}",
                body,
                documents,
                ct);
        }

    }
}
