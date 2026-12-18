using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Exceptions;
using KMLabs.ZakaInsights.Application.Security;
using KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Context;
using KMLabs.ZakaInsights.DataAccess.Documents.Enums;
using KMLabs.ZakaInsights.DataAccess.Salary.Context;
using KMLabs.ZakaInsights.DTOs.Features;
using Microsoft.EntityFrameworkCore;

namespace KMLabs.ZakaInsights.Application.Services
{
    /// <inheritdoc />
    public sealed class DocumentRetentionService : IDocumentRetentionService
    {
        private const string StatementsFolder = "Statements";
        private const string TransactionsFolder = "Transactions";
        private const string PaySlipsFolder = "PaySlips";
        private const string BenefitsFolder = "Benefits";

        private readonly ICapitecBankService _capitecBankService;
        private readonly IDiscoveryBankService _discoveryBankService;
        private readonly ISalaryService _salaryService;
        private readonly IBenefitsService _benefitsService;
        private readonly IDocumentService _documentService;
        private readonly IUserSettingsService _userSettingsService;
        private readonly CapitecBankDbContext _capitecDb;
        private readonly DiscoveryBankDbContext _discoveryDb;
        private readonly SalaryDbContext _salaryDb;
        private readonly ICurrentUserContext _currentUser;
        private readonly IFeatureAvailabilityService _featureAvailability;

        /// <summary>
        /// Initializes a new instance of the <see cref="DocumentRetentionService"/> class.
        /// </summary>
        /// <param name="capitecBankService">The existing Capitec import service.</param>
        /// <param name="discoveryBankService">The existing Discovery import service.</param>
        /// <param name="salaryService">The existing salary import service.</param>
        /// <param name="benefitsService">The provider-neutral benefits service.</param>
        /// <param name="documentService">The document storage service.</param>
        /// <param name="userSettingsService">The service that verifies document protection is configured.</param>
        /// <param name="capitecDb">The Capitec data context.</param>
        /// <param name="discoveryDb">The Discovery data context.</param>
        /// <param name="salaryDb">The salary data context.</param>
        /// <param name="currentUser">The current user context.</param>
        /// <param name="featureAvailability">The server settings for retaining source files.</param>
        public DocumentRetentionService(
            ICapitecBankService capitecBankService,
            IDiscoveryBankService discoveryBankService,
            ISalaryService salaryService,
            IBenefitsService benefitsService,
            IDocumentService documentService,
            IUserSettingsService userSettingsService,
            CapitecBankDbContext capitecDb,
            DiscoveryBankDbContext discoveryDb,
            SalaryDbContext salaryDb,
            ICurrentUserContext currentUser,
            IFeatureAvailabilityService featureAvailability)
        {
            _capitecBankService = capitecBankService;
            _discoveryBankService = discoveryBankService;
            _salaryService = salaryService;
            _benefitsService = benefitsService;
            _documentService = documentService;
            _userSettingsService = userSettingsService;
            _capitecDb = capitecDb;
            _discoveryDb = discoveryDb;
            _salaryDb = salaryDb;
            _currentUser = currentUser;
            _featureAvailability = featureAvailability;
        }

        /// <inheritdoc />
        public async Task ImportCapitecStatementAsync(
            Stream content,
            string fileName,
            string? contentType,
            CancellationToken ct = default)
        {
            await EnsureDocumentPasswordIsSetAsync(ct);

            if (!await _featureAvailability.IsEnabledAsync(FeatureNames.PersistBankStatementDocuments, ct))
            {
                await using var processingContent = await CopyToMemoryStreamAsync(content, ct);
                await _capitecBankService.ImportStatementAsync(processingContent, ct);
                return;
            }

            var existingStatementIds = await _capitecDb.Statements
                .Where(statement => statement.Account.UserId == _currentUser.UserId)
                .Select(statement => statement.Id)
                .ToListAsync(ct);
            await using var retainedContent = await CopyToMemoryStreamAsync(content, ct);

            await _capitecBankService.ImportStatementAsync(retainedContent, ct);

            var importedStatements = await _capitecDb.Statements
                .Include(statement => statement.Account)
                .Where(statement =>
                    statement.Account.UserId == _currentUser.UserId &&
                    !existingStatementIds.Contains(statement.Id))
                .ToListAsync(ct);

            foreach (var statement in importedStatements)
            {
                retainedContent.Position = 0;
                statement.DocumentId = await _documentService.SaveAsync(
                    retainedContent,
                    fileName,
                    contentType,
                    DocumentType.Statement,
                    StatementsFolder,
                    "CapitecBank",
                    statement.ToDate,
                    ct);
            }

            await _capitecDb.SaveChangesAsync(ct);
        }

        /// <inheritdoc />
        public async Task ImportDiscoveryStatementAsync(
            Stream content,
            string fileName,
            string? contentType,
            CancellationToken ct = default)
        {
            await EnsureDocumentPasswordIsSetAsync(ct);

            if (!await _featureAvailability.IsEnabledAsync(FeatureNames.PersistBankStatementDocuments, ct))
            {
                await using var processingContent = await CopyToMemoryStreamAsync(content, ct);
                await _discoveryBankService.ImportStatementAsync(processingContent, ct);
                return;
            }

            var existingStatementIds = await _discoveryDb.Statements
                .Where(statement => statement.Account.UserId == _currentUser.UserId)
                .Select(statement => statement.Id)
                .ToListAsync(ct);
            await using var retainedContent = await CopyToMemoryStreamAsync(content, ct);

            await _discoveryBankService.ImportStatementAsync(retainedContent, ct);

            var importedStatements = await _discoveryDb.Statements
                .Include(statement => statement.Account)
                .Where(statement =>
                    statement.Account.UserId == _currentUser.UserId &&
                    !existingStatementIds.Contains(statement.Id))
                .ToListAsync(ct);

            foreach (var statement in importedStatements)
            {
                retainedContent.Position = 0;
                statement.DocumentId = await _documentService.SaveAsync(
                    retainedContent,
                    fileName,
                    contentType,
                    DocumentType.Statement,
                    StatementsFolder,
                    "DiscoveryBank",
                    statement.PeriodTo,
                    ct);
            }

            await _discoveryDb.SaveChangesAsync(ct);
        }

        /// <inheritdoc />
        public async Task ImportDiscoveryTransactionsAsync(
            Stream content,
            string fileName,
            string? contentType,
            CancellationToken ct = default)
        {
            await EnsureDocumentPasswordIsSetAsync(ct);

            if (!await _featureAvailability.IsEnabledAsync(FeatureNames.PersistTransactionImportDocuments, ct))
            {
                await using var processingContent = await CopyToMemoryStreamAsync(content, ct);
                await _discoveryBankService.ImportTransactionsCsvAsync(processingContent, fileName, ct);
                return;
            }

            var existingTransactionIds = await _discoveryDb.Transactions
                .Where(transaction => transaction.Statement.Account.UserId == _currentUser.UserId)
                .Select(transaction => transaction.Id)
                .ToListAsync(ct);
            await using var retainedContent = await CopyToMemoryStreamAsync(content, ct);

            await _discoveryBankService.ImportTransactionsCsvAsync(retainedContent, fileName, ct);

            var importedMonths = await _discoveryDb.Transactions
                .AsNoTracking()
                .Where(transaction =>
                    transaction.Statement.Account.UserId == _currentUser.UserId &&
                    !existingTransactionIds.Contains(transaction.Id))
                .Select(transaction => new
                {
                    transaction.Date.Year,
                    transaction.Date.Month
                })
                .Distinct()
                .ToListAsync(ct);

            foreach (var month in importedMonths)
            {
                retainedContent.Position = 0;
                await _documentService.SaveAsync(
                    retainedContent,
                    fileName,
                    contentType,
                    DocumentType.TransactionFile,
                    TransactionsFolder,
                    "DiscoveryBank",
                    new DateTime(month.Year, month.Month, 1, 0, 0, 0, DateTimeKind.Utc),
                    ct);
            }
        }

        /// <inheritdoc />
        public async Task ImportPaySlipAsync(
            Stream content,
            string provider,
            string fileName,
            string? contentType,
            CancellationToken ct = default)
        {
            await EnsureDocumentPasswordIsSetAsync(ct);

            if (!await _featureAvailability.IsEnabledAsync(FeatureNames.PersistPaySlipDocuments, ct))
            {
                await using var processingContent = await CopyToMemoryStreamAsync(content, ct);
                await _salaryService.ImportPaySlipAsync(processingContent, provider, ct);
                return;
            }

            await using var retainedContent = await CopyToMemoryStreamAsync(content, ct);

            var importedPaySlipId = await _salaryService.ImportPaySlipAsync(retainedContent, provider, ct);

            var importedPaySlip = await _salaryDb.PaySlips
                .SingleAsync(
                    paySlip =>
                        paySlip.Id == importedPaySlipId &&
                        paySlip.UserId == _currentUser.UserId,
                    ct);

            retainedContent.Position = 0;
            importedPaySlip.DocumentId = await _documentService.SaveAsync(
                retainedContent,
                fileName,
                contentType,
                DocumentType.PaySlip,
                PaySlipsFolder,
                importedPaySlip.Provider,
                importedPaySlip.SalaryMonth,
                ct);
            await _salaryDb.SaveChangesAsync(ct);
        }

        /// <inheritdoc />
        public async Task ImportBenefitAsync(
            Stream content,
            string benefit,
            string provider,
            string fileName,
            string? contentType,
            CancellationToken ct = default)
        {
            await EnsureDocumentPasswordIsSetAsync(ct);

            if (!await _featureAvailability.IsEnabledAsync(FeatureNames.PersistBenefitStatementDocuments, ct))
            {
                await using var processingContent = await CopyToMemoryStreamAsync(content, ct);
                await _benefitsService.ImportAsync(processingContent, benefit, provider, ct);
                return;
            }

            await using var retainedContent = await CopyToMemoryStreamAsync(content, ct);

            var importResult = await _benefitsService.ImportAsync(
                retainedContent,
                benefit,
                provider,
                ct);

            retainedContent.Position = 0;
            var documentId = await _documentService.SaveAsync(
                retainedContent,
                fileName,
                contentType,
                DocumentType.BenefitStatement,
                BenefitsFolder,
                provider,
                importResult.StatementMonth,
                ct);
            await _benefitsService.LinkDocumentAsync(
                benefit,
                provider,
                importResult.StatementId,
                documentId,
                ct);
        }

        private static async Task<MemoryStream> CopyToMemoryStreamAsync(Stream content, CancellationToken ct)
        {
            var memory = new MemoryStream();
            try
            {
                await content.CopyToAsync(memory, ct);
                memory.Position = 0;
                return memory;
            }
            catch
            {
                await memory.DisposeAsync();
                throw;
            }
        }

        private async Task EnsureDocumentPasswordIsSetAsync(CancellationToken ct)
        {
            var status = await _userSettingsService.GetDocumentPasswordStatusAsync(ct);
            if (!status.IsSet)
            {
                throw new DocumentPasswordRequiredException();
            }
        }
    }
}
