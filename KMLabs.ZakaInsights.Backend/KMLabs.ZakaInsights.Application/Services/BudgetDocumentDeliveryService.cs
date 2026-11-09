using KMLabs.Queueing.Interfaces;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Models.Budgets;
using KMLabs.ZakaInsights.Application.Options;
using KMLabs.ZakaInsights.Application.Security;
using KMLabs.ZakaInsights.Application.Templates.Emails;
using KMLabs.ZakaInsights.DataAccess.Auth.Context;
using KMLabs.ZakaInsights.DataAccess.Settings.Context;
using KMLabs.ZakaInsights.DataAccess.Settings.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using KMLabs.ZakaInsights.Application.Models;
using KMLabs.ZakaInsights.DTOs.Documents;
using KMLabs.ZakaInsights.DTOs.Features;

namespace KMLabs.ZakaInsights.Application.Services
{
    /// <summary>
    /// Generates and emails budget reports for manual requests and due automated delivery schedules.
    /// </summary>
    public sealed class BudgetDocumentDeliveryService : IBudgetDocumentDeliveryService
    {
        private readonly AuthDbContext _authDb;
        private readonly SettingsDbContext _settingsDb;
        private readonly IUserExecutionContext _userExecutionContext;
        private readonly ICurrentUserContext _currentUserContext;
        private readonly IDocumentGenerationService _documentGenerationService;
        private readonly IBudgetService _budgetService;
        private readonly BudgetDocumentDeliveryDefaults _deliveryDefaults;
        private readonly IBudgetDocumentEmailSender _emailSender;
        private readonly IRazorComponentRenderer _razorComponentRenderer;
        private readonly IMessageQueuePublisher _messageQueuePublisher;
        private readonly BudgetFinalizationQueueOptions _queueOptions;
        private readonly IFeatureAvailabilityService _featureAvailability;
        private readonly ILogger<BudgetDocumentDeliveryService> _logger;

        /// <summary>
        /// Creates a new budget document delivery service.
        /// </summary>
        /// <param name="authDb">The authentication data context that provides registered users.</param>
        /// <param name="settingsDb">The settings data context that provides delivery preferences.</param>
        /// <param name="userExecutionContext">The execution context used to process each user's financial data.</param>
        /// <param name="currentUserContext">The signed-in user context used for manual delivery.</param>
        /// <param name="documentGenerationService">The service that generates protected budget reports.</param>
        /// <param name="budgetService">The service that provides budget-period boundaries.</param>
        /// <param name="deliveryDefaults">The configured fallback delivery schedule.</param>
        /// <param name="emailSender">The service that sends generated reports by email.</param>
        /// <param name="razorComponentRenderer">The renderer used to create the customer email body.</param>
        /// <param name="messageQueuePublisher">The publisher used to enqueue customer-requested email delivery.</param>
        /// <param name="queueOptions">The budget background-work queue configuration.</param>
        /// <param name="featureAvailability">The service used to enforce document email feature gates.</param>
        /// <param name="logger">The logger used for delivery diagnostics.</param>
        public BudgetDocumentDeliveryService(
            AuthDbContext authDb,
            SettingsDbContext settingsDb,
            IUserExecutionContext userExecutionContext,
            ICurrentUserContext currentUserContext,
            IDocumentGenerationService documentGenerationService,
            IBudgetService budgetService,
            BudgetDocumentDeliveryDefaults deliveryDefaults,
            IBudgetDocumentEmailSender emailSender,
            IRazorComponentRenderer razorComponentRenderer,
            IMessageQueuePublisher messageQueuePublisher,
            IOptions<BudgetFinalizationQueueOptions> queueOptions,
            IFeatureAvailabilityService featureAvailability,
            ILogger<BudgetDocumentDeliveryService> logger)
        {
            _authDb = authDb;
            _settingsDb = settingsDb;
            _userExecutionContext = userExecutionContext;
            _currentUserContext = currentUserContext;
            _documentGenerationService = documentGenerationService;
            _budgetService = budgetService;
            _deliveryDefaults = deliveryDefaults;
            _emailSender = emailSender;
            _razorComponentRenderer = razorComponentRenderer;
            _messageQueuePublisher = messageQueuePublisher;
            _queueOptions = queueOptions.Value;
            _featureAvailability = featureAvailability;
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
        public async Task QueueAsync(
            string documentId,
            CancellationToken ct = default)
        {
            await EnsureOnDemandDeliveryAvailableAsync(ct);
            var user = await _authDb.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(item => item.Id == _currentUserContext.UserId, ct)
                ?? throw new InvalidOperationException("The registered user account was not found.");
            var documentInfo = (await _documentGenerationService.GetAvailableDocumentsAsync(ct))
                .FirstOrDefault(document => document.Id == documentId)
                ?? throw new KeyNotFoundException("The requested document was not found.");

            await EnsureDocumentPasswordIsSetAsync(user.Id, ct);
            await _messageQueuePublisher.PublishAsync(
                _queueOptions.QueueName,
                new BudgetFinalizationWorkItem(
                    user.Id,
                    0,
                    BudgetFinalizationWorkType.RequestedDocumentDelivery,
                    documentInfo.Id),
                ct);
        }

        /// <inheritdoc />
        public async Task DeliverFinalizedAsync(int budgetId, CancellationToken ct = default)
        {
            var user = await _authDb.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(item => item.Id == _currentUserContext.UserId, ct)
                ?? throw new InvalidOperationException("The registered user account was not found.");
            var budget = (await _budgetService.GetBudgetsAsync(ct))
                .SingleOrDefault(item => item.Id == budgetId && item.IsFinalized)
                ?? throw new KeyNotFoundException("The finalized budget was not found.");

            var document = await _documentGenerationService.GenerateFinalizedAsync(budget.Id, ct);

            var generatedReportEmailsEnabled = await _settingsDb.UserSettings
                .AsNoTracking()
                .Where(settings => settings.UserId == user.Id)
                .Select(settings => (bool?)settings.GeneratedReportEmailsEnabled)
                .SingleOrDefaultAsync(ct) ?? true;
            if (!generatedReportEmailsEnabled)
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
        public async Task DeliverInterimAsync(
            int budgetId,
            DateTime reportThrough,
            CancellationToken ct = default)
        {
            var user = await _authDb.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(item => item.Id == _currentUserContext.UserId, ct)
                ?? throw new InvalidOperationException("The registered user account was not found.");
            var normalizedReportThrough = reportThrough.Date;
            var budget = (await _budgetService.GetBudgetsAsync(ct))
                .SingleOrDefault(item => item.Id == budgetId && item.IsCommitted && !item.IsFinalized &&
                    item.PeriodStartDate.Date <= normalizedReportThrough &&
                    item.PeriodEndDate.Date >= normalizedReportThrough)
                ?? throw new KeyNotFoundException("The budget for the requested progress report was not found.");
            var document = await _documentGenerationService.GenerateInterimAsync(
                budget.Id,
                normalizedReportThrough,
                ct);

            await SendAsync(
                user.Email,
                user.Name,
                budget.PeriodStartDate,
                normalizedReportThrough,
                [document],
                ct,
                true);
        }

        /// <inheritdoc />
        public async Task QueueCurrentAsync(CancellationToken ct = default)
        {
            await EnsureOnDemandDeliveryAvailableAsync(ct);
            var user = await _authDb.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(item => item.Id == _currentUserContext.UserId, ct)
                ?? throw new InvalidOperationException("The registered user account was not found.");
            var interimReportsEnabled = await _settingsDb.UserSettings
                .AsNoTracking()
                .Where(settings => settings.UserId == user.Id)
                .Select(settings => (bool?)settings.InterimBudgetReportsEnabled)
                .SingleOrDefaultAsync(ct) ?? false;
            if (!interimReportsEnabled)
            {
                throw new InvalidOperationException(
                    "Enable interim budget reports in Settings before requesting a progress report.");
            }

            var reportThrough = DateTime.Today;
            var budget = (await _budgetService.GetBudgetsAsync(ct))
                .Where(item => item.IsCommitted && !item.IsFinalized)
                .Where(item => item.PeriodStartDate.Date <= reportThrough &&
                    item.PeriodEndDate.Date >= reportThrough)
                .OrderByDescending(item => item.PeriodStartDate)
                .FirstOrDefault()
                ?? throw new InvalidOperationException("There is no active budget available to report on.");

            await EnsureDocumentPasswordIsSetAsync(user.Id, ct);
            await _messageQueuePublisher.PublishAsync(
                _queueOptions.QueueName,
                new BudgetFinalizationWorkItem(
                    user.Id,
                    budget.Id,
                    BudgetFinalizationWorkType.InterimDocumentDelivery,
                    ReportThrough: reportThrough),
                ct);
        }

        /// <inheritdoc />
        public async Task<int> DeliverLatestClosedPeriodsAsync(CancellationToken ct = default)
        {
            var users = await _authDb.Users
                .AsNoTracking()
                .Where(user => user.EmailVerified)
                .OrderBy(user => user.Id)
                .ToListAsync(ct);
            var userIds = users.Select(user => user.Id).ToList();
            var settingsByUserId = await _settingsDb.UserSettings
                .Where(settings => userIds.Contains(settings.UserId))
                .ToDictionaryAsync(settings => settings.UserId, StringComparer.Ordinal, ct);
            var deliveredCount = 0;

            foreach (var user in users)
            {
                ct.ThrowIfCancellationRequested();
                settingsByUserId.TryGetValue(user.Id, out var settings);
                if (settings?.GeneratedReportEmailsEnabled == false)
                {
                    continue;
                }

                try
                {
                    using var userScope = _userExecutionContext.BeginScope(user.Id);
                    var availableDocuments = await _documentGenerationService.GetDeliverableDocumentsAsync(ct);
                    var documentInfo = availableDocuments
                        .Where(document => document.PeriodEnd.Date < DateTime.Today &&
                            (settings?.LastBudgetDocumentDeliveredPeriodEnd is null ||
                                document.PeriodEnd > settings.LastBudgetDocumentDeliveredPeriodEnd.Value))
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
                    var dayOfMonth = settings?.BudgetDocumentDeliveryDayOfMonth ?? _deliveryDefaults.DayOfMonth;
                    var runAt = settings?.BudgetDocumentDeliveryTime ?? _deliveryDefaults.RunAt;
                    var deliveryAt = BudgetDocumentDeliverySchedule.FindOccurrence(
                        documentInfo.PeriodEnd,
                        nextPeriodEnd,
                        dayOfMonth,
                        runAt);

                    if (!deliveryAt.HasValue || localNow < deliveryAt.Value ||
                        (nextPeriodEnd.HasValue && localNow >= nextPeriodEnd.Value.Date))
                        continue;

                    await DeliverAsync(user.Email, user.Name, documentInfo, true, ct);
                    if (settings == null)
                    {
                        settings = new UserSettings { UserId = user.Id };
                        _settingsDb.UserSettings.Add(settings);
                        settingsByUserId[user.Id] = settings;
                    }
                    settings.LastBudgetDocumentDeliveredPeriodEnd = DateTime.SpecifyKind(
                        documentInfo.PeriodEnd.Date,
                        DateTimeKind.Utc);
                    settings.UpdatedAt = DateTime.UtcNow;
                    await _settingsDb.SaveChangesAsync(ct);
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
            CancellationToken ct,
            bool interim = false)
        {
            var body = await _razorComponentRenderer.RenderAsync<BudgetDocumentReady>(
                new Dictionary<string, object?>
                {
                    [nameof(BudgetDocumentReady.Name)] = name,
                    [nameof(BudgetDocumentReady.PeriodStart)] = periodStart,
                    [nameof(BudgetDocumentReady.PeriodEnd)] = periodEnd,
                    [nameof(BudgetDocumentReady.IsInterim)] = interim
                });
            await _emailSender.SendAsync(
                email,
                name,
                interim
                    ? $"Your budget progress report through {periodEnd:dd MMMM yyyy}"
                    : $"Your budget report for {periodEnd:MMMM yyyy}",
                body,
                documents,
                ct);
        }

        private async Task EnsureDocumentPasswordIsSetAsync(
            string userId,
            CancellationToken ct)
        {
            var passwordIsSet = await _settingsDb.UserSettings
                .AsNoTracking()
                .AnyAsync(
                    settings => settings.UserId == userId &&
                        settings.ProtectedDocumentPassword != null,
                    ct);
            if (!passwordIsSet)
            {
                throw new InvalidOperationException("Document password is required.");
            }
        }

        private async Task EnsureOnDemandDeliveryAvailableAsync(CancellationToken ct)
        {
            var onDemandEmailsEnabled = await _featureAvailability.IsEnabledAsync(
                FeatureNames.OnDemandDocumentEmails,
                ct);
            var budgetQueueEnabled = await _featureAvailability.IsEnabledAsync(
                FeatureNames.BudgetBackgroundQueueProcessing,
                ct);
            var emailQueueEnabled = await _featureAvailability.IsEnabledAsync(
                FeatureNames.EmailQueueProcessing,
                ct);

            if (!onDemandEmailsEnabled || !budgetQueueEnabled || !emailQueueEnabled)
            {
                throw new InvalidOperationException(
                    "Document email delivery is currently unavailable. Please try again later.");
            }
        }

    }
}
