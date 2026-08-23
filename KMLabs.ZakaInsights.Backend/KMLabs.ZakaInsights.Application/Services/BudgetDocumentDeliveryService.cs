using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Security;
using KMLabs.ZakaInsights.Application.Templates.Emails;
using KMLabs.ZakaInsights.DataAccess.Auth.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using KMLabs.ZakaInsights.Application.Models;
using KMLabs.ZakaInsights.DataAccess.Auth.Entities;
using KMLabs.ZakaInsights.DTOs.Documents;
using KMLabs.ZakaInsights.DTOs.Settings;
using KMLabs.ZakaInsights.DTOs.Features;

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
        private readonly IFeatureAvailabilityService _featureAvailability;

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
        /// <param name="featureAvailability">The service that controls optional report capabilities.</param>
        public BudgetDocumentDeliveryService(
            AuthDbContext authDb,
            IUserExecutionContext userExecutionContext,
            ICurrentUserContext currentUserContext,
            IDocumentGenerationService documentGenerationService,
            IBudgetService budgetService,
            BudgetDocumentDeliveryDefaults deliveryDefaults,
            IBudgetDocumentEmailSender emailSender,
            IRazorComponentRenderer razorComponentRenderer,
            ILogger<BudgetDocumentDeliveryService> logger,
            IFeatureAvailabilityService featureAvailability)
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
            _featureAvailability = featureAvailability;
        }

        /// <inheritdoc />
        public async Task DeliverAsync(
            string documentId,
            BudgetDocumentDeliveryReportSelection reportSelection,
            CancellationToken ct = default)
        {
            if (!Enum.IsDefined(reportSelection))
            {
                throw new InvalidOperationException("Select a valid budget report type.");
            }

            if (reportSelection != BudgetDocumentDeliveryReportSelection.Standard &&
                !await _featureAvailability.IsEnabledAsync(FeatureNames.AdvancedBudgetReports, ct))
            {
                throw new InvalidOperationException("Advanced budget reports are not currently available.");
            }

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
                GetReportTypes(reportSelection),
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

            var reportTypes = await _featureAvailability.IsEnabledAsync(
                FeatureNames.AdvancedBudgetReports,
                ct)
                ? GetReportTypes(BudgetDocumentDeliveryReportSelection.Both)
                : GetReportTypes(BudgetDocumentDeliveryReportSelection.Standard);
            var documents = new List<GeneratedDocument>(reportTypes.Count);
            foreach (var reportType in reportTypes)
            {
                ct.ThrowIfCancellationRequested();
                documents.Add(await _documentGenerationService.GenerateFinalizedAsync(
                    budget.Id,
                    reportType,
                    ct));
            }

            if (user.Settings?.GeneratedReportEmailsEnabled == false)
            {
                _logger.LogInformation(
                    "Generated finalized budget reports for user {UserId} without sending email because generated report emails are disabled.",
                    user.Id);
                return;
            }

            await SendAsync(
                user.Email,
                user.Name,
                budget.PeriodStartDate,
                budget.PeriodEndDate,
                reportTypes,
                documents,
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

                    var reportSelection = ToReportSelection(
                        user.Settings?.BudgetDocumentDeliveryReportSelection ??
                        (int)BudgetDocumentDeliveryReportSelection.Standard);
                    if (reportSelection != BudgetDocumentDeliveryReportSelection.Standard &&
                        !await _featureAvailability.IsEnabledAsync(FeatureNames.AdvancedBudgetReports, ct))
                    {
                        reportSelection = BudgetDocumentDeliveryReportSelection.Standard;
                    }

                    var reportTypes = GetReportTypes(reportSelection);
                    await DeliverAsync(user.Email, user.Name, documentInfo, true, reportTypes, ct);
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
            IReadOnlyCollection<BudgetReportType> reportTypes,
            CancellationToken ct)
        {
            var documents = new List<GeneratedDocument>(reportTypes.Count);
            foreach (var reportType in reportTypes)
            {
                ct.ThrowIfCancellationRequested();
                documents.Add(automated
                    ? await _documentGenerationService.GenerateDeliverableAsync(documentInfo.Id, reportType, ct)
                    : await _documentGenerationService.GenerateAsync(documentInfo.Id, reportType, ct));
            }

            await SendAsync(
                email,
                name,
                documentInfo.PeriodStart,
                documentInfo.PeriodEnd,
                reportTypes,
                documents,
                ct);
        }

        private async Task SendAsync(
            string email,
            string name,
            DateTime periodStart,
            DateTime periodEnd,
            IReadOnlyCollection<BudgetReportType> reportTypes,
            IReadOnlyCollection<GeneratedDocument> documents,
            CancellationToken ct)
        {
            var reportSelection = ToReportSelection(reportTypes);
            var body = await _razorComponentRenderer.RenderAsync<BudgetDocumentReady>(
                new Dictionary<string, object?>
                {
                    [nameof(BudgetDocumentReady.Name)] = name,
                    [nameof(BudgetDocumentReady.PeriodStart)] = periodStart,
                    [nameof(BudgetDocumentReady.PeriodEnd)] = periodEnd,
                    [nameof(BudgetDocumentReady.ReportSelection)] = reportSelection
                });
            await _emailSender.SendAsync(
                email,
                name,
                $"Your budget insights for {periodEnd:MMMM yyyy}",
                body,
                documents,
                ct);
        }

        private static BudgetDocumentDeliveryReportSelection ToReportSelection(int selection)
        {
            return Enum.IsDefined(typeof(BudgetDocumentDeliveryReportSelection), selection)
                ? (BudgetDocumentDeliveryReportSelection)selection
                : BudgetDocumentDeliveryReportSelection.Standard;
        }

        private static IReadOnlyCollection<BudgetReportType> GetReportTypes(
            BudgetDocumentDeliveryReportSelection selection)
        {
            return selection switch
            {
                BudgetDocumentDeliveryReportSelection.Advanced => [BudgetReportType.Advanced],
                BudgetDocumentDeliveryReportSelection.Both =>
                    [BudgetReportType.Standard, BudgetReportType.Advanced],
                _ => [BudgetReportType.Standard]
            };
        }

        private static BudgetDocumentDeliveryReportSelection ToReportSelection(
            IReadOnlyCollection<BudgetReportType> reportTypes)
        {
            if (reportTypes.Count > 1)
            {
                return BudgetDocumentDeliveryReportSelection.Both;
            }

            return reportTypes.Contains(BudgetReportType.Advanced)
                ? BudgetDocumentDeliveryReportSelection.Advanced
                : BudgetDocumentDeliveryReportSelection.Standard;
        }
    }
}
