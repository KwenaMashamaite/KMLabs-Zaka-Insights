using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Security;
using KMLabs.ZakaInsights.Application.Templates.Emails;
using KMLabs.ZakaInsights.DataAccess.Auth.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace KMLabs.ZakaInsights.Application.Services
{
    /// <inheritdoc />
    public sealed class BudgetDocumentDeliveryService : IBudgetDocumentDeliveryService
    {
        private readonly AuthDbContext _authDb;
        private readonly IUserExecutionContext _userExecutionContext;
        private readonly ICurrentUserContext _currentUserContext;
        private readonly IDocumentGenerationService _documentGenerationService;
        private readonly IBudgetDocumentEmailSender _emailSender;
        private readonly IRazorComponentRenderer _razorComponentRenderer;
        private readonly ILogger<BudgetDocumentDeliveryService> _logger;

        /// <summary>
        /// Creates a new budget document delivery service.
        /// </summary>
        public BudgetDocumentDeliveryService(
            AuthDbContext authDb,
            IUserExecutionContext userExecutionContext,
            ICurrentUserContext currentUserContext,
            IDocumentGenerationService documentGenerationService,
            IBudgetDocumentEmailSender emailSender,
            IRazorComponentRenderer razorComponentRenderer,
            ILogger<BudgetDocumentDeliveryService> logger)
        {
            _authDb = authDb;
            _userExecutionContext = userExecutionContext;
            _currentUserContext = currentUserContext;
            _documentGenerationService = documentGenerationService;
            _emailSender = emailSender;
            _razorComponentRenderer = razorComponentRenderer;
            _logger = logger;
        }

        /// <inheritdoc />
        public async Task DeliverAsync(
            string documentId,
            KMLabs.ZakaInsights.DTOs.Documents.BudgetReportType reportType,
            CancellationToken ct = default)
        {
            var user = await _authDb.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(item => item.Id == _currentUserContext.UserId, ct)
                ?? throw new InvalidOperationException("The registered user account was not found.");
            var documentInfo = (await _documentGenerationService.GetAvailableDocumentsAsync(ct))
                .FirstOrDefault(document => document.Id == documentId)
                ?? throw new KeyNotFoundException("The requested document was not found.");

            await DeliverAsync(user.Email, user.Name, documentInfo, false, reportType, ct);
        }

        /// <inheritdoc />
        public async Task<int> DeliverLatestClosedPeriodsAsync(CancellationToken ct = default)
        {
            var users = await _authDb.Users
                .AsNoTracking()
                .Where(user => user.EmailVerified)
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
                        .Where(document => document.PeriodEnd.Date < DateTime.Today)
                        .OrderByDescending(document => document.PeriodEnd)
                        .FirstOrDefault();

                    if (documentInfo == null)
                    {
                        _logger.LogInformation(
                            "No closed budget period document was available for user {UserId}.",
                            user.Id);
                        continue;
                    }

                    await DeliverAsync(user.Email, user.Name, documentInfo, true, KMLabs.ZakaInsights.DTOs.Documents.BudgetReportType.Standard, ct);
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
            KMLabs.ZakaInsights.DTOs.Documents.GeneratedDocumentInfo documentInfo,
            bool automated,
            KMLabs.ZakaInsights.DTOs.Documents.BudgetReportType reportType,
            CancellationToken ct)
        {
            var document = automated
                ? await _documentGenerationService.GenerateDeliverableAsync(documentInfo.Id, reportType, ct)
                : await _documentGenerationService.GenerateAsync(documentInfo.Id, reportType, ct);
            var body = await _razorComponentRenderer.RenderAsync<BudgetDocumentReady>(
                new Dictionary<string, object?>
                {
                    [nameof(BudgetDocumentReady.Name)] = name,
                    [nameof(BudgetDocumentReady.PeriodStart)] = documentInfo.PeriodStart,
                    [nameof(BudgetDocumentReady.PeriodEnd)] = documentInfo.PeriodEnd
                });
            await _emailSender.SendAsync(
                email,
                name,
                $"Your budget insights for {documentInfo.PeriodEnd:MMMM yyyy}",
                body,
                document,
                ct);
        }
    }
}
