using System.Collections.Concurrent;
using System.Globalization;
using KMLabs.ZakaInsights.DataAccess.Loans.CarFinance.Context;
using System.Text;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Exceptions;
using KMLabs.ZakaInsights.Application.Models;
using KMLabs.ZakaInsights.Application.Options;
using KMLabs.ZakaInsights.Application.Security;
using KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Context;
using KMLabs.ZakaInsights.DataAccess.Documents.Context;
using KMLabs.ZakaInsights.DataAccess.Documents.Entities;
using KMLabs.ZakaInsights.DataAccess.Documents.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace KMLabs.ZakaInsights.Application.Services
{
    /// <inheritdoc />
    public sealed class DocumentService : IDocumentService
    {
        private const string PdfContentType = "application/pdf";
        private const string CsvContentType = "text/csv";
        private static readonly ConcurrentDictionary<string, SemaphoreSlim> GeneratedDocumentLocks = new();

        private readonly DocumentsDbContext _db;
        private readonly CapitecBankDbContext _capitecDb;
        private readonly DiscoveryBankDbContext _discoveryDb;
        private readonly ICurrentUserContext _currentUser;
        private readonly IUserSettingsService _userSettingsService;
        private readonly IStoredDocumentProtector _protector;
        private readonly IStoredDocumentPasswordProtector _passwordProtector;
        private readonly DocumentStorageOptions _options;
        private readonly ILogger<DocumentService> _logger;
        private readonly CarFinanceDbContext? _carFinanceDb;

        /// <summary>
        /// Initializes a new instance of the <see cref="DocumentService"/> class.
        /// </summary>
        /// <param name="db">The document metadata context.</param>
        /// <param name="capitecDb">The context containing imported Capitec statement periods.</param>
        /// <param name="discoveryDb">The context containing imported Discovery statement periods.</param>
        /// <param name="currentUser">The current user context.</param>
        /// <param name="userSettingsService">The service that provides the customer's document password.</param>
        /// <param name="protector">The service that protects retained document content.</param>
        /// <param name="passwordProtector">The service that protects per-document password metadata.</param>
        /// <param name="options">The document storage options.</param>
        /// <param name="logger">The logger used for document diagnostics.</param>
        /// <param name="carFinanceDb">The optional context containing imported car finance statement periods and agreement references.</param>
        public DocumentService(
            DocumentsDbContext db,
            CapitecBankDbContext capitecDb,
            DiscoveryBankDbContext discoveryDb,
            ICurrentUserContext currentUser,
            IUserSettingsService userSettingsService,
            IStoredDocumentProtector protector,
            IStoredDocumentPasswordProtector passwordProtector,
            IOptions<DocumentStorageOptions> options,
            ILogger<DocumentService> logger, CarFinanceDbContext? carFinanceDb = null)
        {
            _db = db;
            _capitecDb = capitecDb;
            _discoveryDb = discoveryDb;
            _currentUser = currentUser;
            _userSettingsService = userSettingsService;
            _protector = protector;
            _passwordProtector = passwordProtector;
            _options = options.Value;
            _logger = logger;
            _carFinanceDb = carFinanceDb;
        }

        /// <inheritdoc />
        public Task<int> SaveAsync(
            Stream content,
            string originalFileName,
            string? contentType,
            DocumentType documentType,
            string documentFolder,
            string provider,
            DateTime documentMonth,
            CancellationToken ct = default) =>
            SaveCoreAsync(
                content,
                originalFileName,
                contentType,
                documentType,
                documentFolder,
                provider,
                documentMonth,
                null,
                ct);

        /// <inheritdoc />
        public async Task<int> SaveGeneratedAsync(
            Stream content,
            string originalFileName,
            string? contentType,
            DocumentType documentType,
            string documentFolder,
            string provider,
            DateTime documentMonth,
            string storageKey,
            CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(storageKey))
                throw new ArgumentException("A generated document storage key is required.", nameof(storageKey));

            var lockKey = $"{_currentUser.UserId}:{storageKey}";
            var generationLock = GeneratedDocumentLocks.GetOrAdd(
                lockKey,
                static _ => new SemaphoreSlim(1, 1));
            await generationLock.WaitAsync(ct);

            try
            {
                var existingId = await _db.Documents
                    .AsNoTracking()
                    .Where(document =>
                        document.UserId == _currentUser.UserId &&
                        document.StorageKey == storageKey)
                    .Select(document => (int?)document.Id)
                    .SingleOrDefaultAsync(ct);
                if (existingId.HasValue)
                    return existingId.Value;

                return await SaveCoreAsync(
                    content,
                    originalFileName,
                    contentType,
                    documentType,
                    documentFolder,
                    provider,
                    documentMonth,
                    storageKey,
                    ct);
            }
            finally
            {
                generationLock.Release();
            }
        }

        /// <inheritdoc />
        public async Task<DocumentDownload> ProtectGeneratedAsync(
            Stream content,
            string fileName,
            string? contentType,
            CancellationToken ct = default)
        {
            var password = await _userSettingsService.GetDocumentPasswordAsync(ct)
                ?? throw new DocumentPasswordRequiredException();
            var safeFileName = SanitizeFileName(fileName, DocumentType.BudgetDocument);
            var normalizedContentType = NormalizeContentType(contentType, safeFileName);

            if (content.CanSeek)
                content.Position = 0;

            await using var unprotectedContent = new MemoryStream();
            await content.CopyToAsync(unprotectedContent, ct);
            var protectedContent = _protector.Protect(
                unprotectedContent.ToArray(),
                normalizedContentType,
                password,
                ct);

            return new DocumentDownload(
                protectedContent,
                normalizedContentType,
                safeFileName);
        }

        private async Task<int> SaveCoreAsync(
            Stream content,
            string originalFileName,
            string? contentType,
            DocumentType documentType,
            string documentFolder,
            string provider,
            DateTime documentMonth,
            string? storageKey,
            CancellationToken ct)
        {
            var password = await _userSettingsService.GetDocumentPasswordAsync(ct)
                ?? throw new DocumentPasswordRequiredException();
            var normalizedMonth = NormalizeMonth(documentMonth);
            var normalizedProvider = NormalizeProvider(provider);
            var safeOriginalFileName = SanitizeFileName(originalFileName, documentType);
            var normalizedContentType = NormalizeContentType(contentType, safeOriginalFileName);
            var rootPath = GetRootPath();
            var documentRoot = Path.Combine(
                rootPath,
                SanitizePathSegment(documentFolder));
            var year = normalizedMonth.Year.ToString(CultureInfo.InvariantCulture);
            var targetFolder = documentType == DocumentType.BudgetDocument
                ? Path.Combine(documentRoot, year)
                : Path.Combine(
                    documentRoot,
                    normalizedProvider,
                    year,
                    normalizedMonth.ToString("MMMM", CultureInfo.InvariantCulture));
            Directory.CreateDirectory(targetFolder);

            var storedFileName = GetAvailableFileName(targetFolder, safeOriginalFileName);
            var fullPath = Path.Combine(targetFolder, storedFileName);

            if (content.CanSeek)
            {
                content.Position = 0;
            }

            await using var unprotectedContent = new MemoryStream();
            await content.CopyToAsync(unprotectedContent, ct);
            var protectedContent = _protector.Protect(
                unprotectedContent.ToArray(),
                normalizedContentType,
                password,
                ct);

            await using (var fileStream = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true))
            {
                await fileStream.WriteAsync(protectedContent, ct);
            }

            var relativePath = Path.GetRelativePath(rootPath, fullPath).Replace(Path.DirectorySeparatorChar, '/');
            var fileInfo = new FileInfo(fullPath);
            var document = new Document
            {
                UserId = _currentUser.UserId,
                DocumentType = documentType,
                OriginalFileName = safeOriginalFileName,
                StoredFileName = storedFileName,
                ContentType = normalizedContentType,
                SizeBytes = fileInfo.Length,
                RelativePath = relativePath,
                StorageKey = storageKey,
                ProtectedPassword = _passwordProtector.Protect(password),
                CreatedAtUtc = DateTime.UtcNow
            };

            _db.Documents.Add(document);
            await _db.SaveChangesAsync(ct);
            _logger.LogInformation("Stored {DocumentType} document at {RelativePath}.", documentType, relativePath);

            return document.Id;
        }

        /// <inheritdoc />
        public async Task<DocumentDownload> GetAsync(int documentId, CancellationToken ct = default)
        {
            var document = await _db.Documents
                .AsNoTracking()
                .SingleOrDefaultAsync(item => item.Id == documentId && item.UserId == _currentUser.UserId, ct)
                ?? throw new KeyNotFoundException("The selected document could not be found.");

            return await PrepareDownloadAsync(document, ct);
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<StoredDocumentInfo>> GetStoredDocumentsAsync(
            CancellationToken ct = default)
        {
            var documents = await _db.Documents
                .AsNoTracking()
                .Where(document =>
                    document.UserId == _currentUser.UserId &&
                    (document.DocumentType == DocumentType.Statement ||
                     document.DocumentType == DocumentType.PaySlip ||
                     document.DocumentType == DocumentType.CarFinanceStatement))
                .OrderByDescending(document => document.CreatedAtUtc)
                .ToListAsync(ct);
            var statementIds = documents
                .Where(document => document.DocumentType == DocumentType.Statement)
                .Select(document => document.Id)
                .ToArray();
            var statementPeriods = await GetStatementPeriodsAsync(statementIds, ct);
            if (_carFinanceDb != null)
            {
                var financeIds = documents.Where(document => document.DocumentType == DocumentType.CarFinanceStatement).Select(document => document.Id).ToArray();
                if (financeIds.Length > 0)
                {
                    var financePeriods = await _carFinanceDb.Statements.AsNoTracking()
                        .Where(statement => statement.Account.UserId == _currentUser.UserId && statement.DocumentId.HasValue && financeIds.Contains(statement.DocumentId.Value))
                        .Select(statement => new { Id = statement.DocumentId!.Value, statement.PeriodStart, statement.PeriodEnd, statement.Account.AccountNumber }).ToListAsync(ct);
                    foreach (var period in financePeriods) statementPeriods[period.Id] = (period.PeriodStart, period.PeriodEnd, "Car finance", GetAccountLastFour(period.AccountNumber));
                }
            }
            var availableDocuments = new List<StoredDocumentInfo>(documents.Count);

            foreach (var document in documents)
            {
                ct.ThrowIfCancellationRequested();

                try
                {
                    if (!File.Exists(GetStoredFilePath(document.RelativePath)))
                        continue;

                    var pathSegments = document.RelativePath
                        .Split('/', StringSplitOptions.RemoveEmptyEntries);
                    var provider = pathSegments.Length > 1
                        ? FormatProvider(pathSegments[1])
                        : "Unknown provider";
                    var documentMonth = GetDocumentMonth(pathSegments, document.CreatedAtUtc);

                    var hasPeriod = statementPeriods.TryGetValue(document.Id, out var period);
                    availableDocuments.Add(new StoredDocumentInfo(
                        document.Id,
                        document.DocumentType,
                        document.OriginalFileName,
                        document.ContentType,
                        provider,
                        documentMonth,
                        document.CreatedAtUtc,
                        hasPeriod ? period.From : null,
                        hasPeriod ? period.To : null)
                    {
                        AccountType = hasPeriod ? period.AccountType : null,
                        AccountLastFour = hasPeriod ? period.AccountLastFour : null
                    });
                }
                catch (InvalidOperationException ex)
                {
                    _logger.LogWarning(
                        ex,
                        "Stored document {DocumentId} has an invalid storage path.",
                        document.Id);
                }
            }

            var statements = availableDocuments
                .Where(document => document.DocumentType == DocumentType.Statement);
            var latestPaySlips = availableDocuments
                .Where(document => document.DocumentType == DocumentType.PaySlip)
                .GroupBy(document => new
                {
                    document.Provider,
                    document.DocumentMonth.Year,
                    document.DocumentMonth.Month
                })
                .Select(group => group
                    .OrderByDescending(document => document.CreatedAtUtc)
                    .ThenByDescending(document => document.Id)
                    .First());

            return statements
                .Concat(availableDocuments.Where(document => document.DocumentType == DocumentType.CarFinanceStatement))
                .Concat(latestPaySlips)
                .OrderByDescending(document => document.DocumentMonth)
                .ThenByDescending(document => document.CreatedAtUtc)
                .ToList();
        }

        private async Task<Dictionary<int, (DateTime From, DateTime To, string? AccountType, string? AccountLastFour)>> GetStatementPeriodsAsync(
            int[] documentIds,
            CancellationToken ct)
        {
            if (documentIds.Length == 0)
            {
                return [];
            }

            var capitecPeriods = await _capitecDb.Statements
                .AsNoTracking()
                .Where(statement =>
                    statement.Account.UserId == _currentUser.UserId &&
                    statement.DocumentId.HasValue &&
                    documentIds.Contains(statement.DocumentId.Value))
                .Select(statement => new
                {
                    Id = statement.DocumentId!.Value,
                    From = statement.FromDate,
                    To = statement.ToDate,
                    AccountId = statement.Account.Id,
                    AccountType = statement.Account.AccountType.Name,
                    AccountNumber = statement.Account.AccountNumber
                })
                .ToListAsync(ct);
            var discoveryPeriods = await _discoveryDb.Statements
                .AsNoTracking()
                .Where(statement =>
                    statement.Account.UserId == _currentUser.UserId &&
                    statement.DocumentId.HasValue &&
                    documentIds.Contains(statement.DocumentId.Value))
                .Select(statement => new
                {
                    Id = statement.DocumentId!.Value,
                    From = statement.PeriodFrom,
                    To = statement.PeriodTo,
                    AccountId = statement.Account.Id,
                    AccountType = statement.Account.AccountType,
                    AccountNumber = statement.Account.AccountNumber
                })
                .ToListAsync(ct);

            var periods = capitecPeriods.Select(period => new
                {
                    period.Id,
                    period.From,
                    period.To,
                    AccountKey = $"capitec:{period.AccountId}",
                    AccountType = NormalizeAccountType(period.AccountType),
                    period.AccountNumber
                })
                .Concat(discoveryPeriods.Select(period => new
                {
                    period.Id,
                    period.From,
                    period.To,
                    AccountKey = $"discovery:{period.AccountId}",
                    AccountType = NormalizeAccountType(period.AccountType.ToString()),
                    period.AccountNumber
                }));

            return periods
                .GroupBy(period => period.Id)
                .ToDictionary(
                    group => group.Key,
                    group =>
                    {
                        var accountKeys = group.Select(period => period.AccountKey).Distinct().ToArray();
                        var account = accountKeys.Length == 1 ? group.First() : null;
                        return (group.Min(period => period.From), group.Max(period => period.To),
                            account?.AccountType, GetAccountLastFour(account?.AccountNumber));
                    });
        }

        private static string? NormalizeAccountType(string? accountType)
        {
            return accountType?.Trim().ToLowerInvariant() switch
            {
                "current" or "current account" or "transaction" or "transactionaccount" or "transaction account" => "Transaction account",
                "credit" or "creditcard" or "credit card" => "Credit card",
                "savings" or "savingsaccount" or "savings account" => "Savings account",
                null or "" or "0" => null,
                _ => accountType
            };
        }

        private static string? GetAccountLastFour(string? number)
        {
            if (string.IsNullOrWhiteSpace(number))
            {
                return null;
            }

            var digits = number.Replace(" ", string.Empty).Replace("-", string.Empty);
            return digits.Length >= 4 && digits.All(char.IsAsciiDigit) ? digits[^4..] : null;
        }

        /// <inheritdoc />
        public async Task<IReadOnlySet<int>> GetAvailableIdsAsync(
            IReadOnlyCollection<int> documentIds,
            CancellationToken ct = default)
        {
            if (documentIds.Count == 0)
                return new HashSet<int>();

            var documents = await _db.Documents
                .AsNoTracking()
                .Where(document =>
                    document.UserId == _currentUser.UserId &&
                    documentIds.Contains(document.Id))
                .Select(document => new
                {
                    document.Id,
                    document.RelativePath
                })
                .ToListAsync(ct);
            var availableIds = new HashSet<int>();

            foreach (var document in documents)
            {
                ct.ThrowIfCancellationRequested();
                try
                {
                    if (File.Exists(GetStoredFilePath(document.RelativePath)))
                        availableIds.Add(document.Id);
                }
                catch (InvalidOperationException ex)
                {
                    _logger.LogWarning(
                        ex,
                        "Stored document {DocumentId} has an invalid storage path.",
                        document.Id);
                }
            }

            return availableIds;
        }

        /// <inheritdoc />
        public async Task<DocumentDownload?> GetByStorageKeyAsync(
            string storageKey,
            CancellationToken ct = default)
        {
            var document = await _db.Documents
                .SingleOrDefaultAsync(
                    item => item.UserId == _currentUser.UserId &&
                        item.StorageKey == storageKey,
                    ct);

            if (document == null)
                return null;

            var fullPath = GetStoredFilePath(document.RelativePath);
            if (!File.Exists(fullPath) && document.DocumentType == DocumentType.BudgetDocument)
            {
                _db.Documents.Remove(document);
                await _db.SaveChangesAsync(ct);
                _logger.LogWarning(
                    "Removed stale metadata for missing generated budget document {DocumentId}.",
                    document.Id);
                return null;
            }

            return await PrepareDownloadAsync(document, ct);
        }

        private async Task<DocumentDownload> PrepareDownloadAsync(
            Document document,
            CancellationToken ct)
        {
            var fullPath = GetStoredFilePath(document.RelativePath);
            if (!File.Exists(fullPath))
            {
                throw new KeyNotFoundException(
                    "The stored document file is no longer available. Re-import the source document to restore it.");
            }

            var password = document.ProtectedPassword == null
                ? await _userSettingsService.GetDocumentPasswordAsync(ct)
                    ?? throw new InvalidOperationException(
                        "Set a document password before opening stored documents.")
                : _passwordProtector.Unprotect(document.ProtectedPassword);
            var storedContent = await File.ReadAllBytesAsync(fullPath, ct);
            var content = _protector.PrepareForDownload(
                storedContent,
                document.ContentType,
                password,
                ct);
            return new DocumentDownload(content, document.ContentType, document.StoredFileName);
        }

        /// <inheritdoc />
        public async Task DeleteAsync(IReadOnlyCollection<int> documentIds, CancellationToken ct = default)
        {
            if (documentIds.Count == 0)
            {
                return;
            }

            var documents = await _db.Documents
                .Where(item => item.UserId == _currentUser.UserId && documentIds.Contains(item.Id))
                .ToListAsync(ct);

            foreach (var document in documents)
            {
                var fullPath = GetStoredFilePath(document.RelativePath);
                if (File.Exists(fullPath))
                {
                    File.Delete(fullPath);
                }
            }

            _db.Documents.RemoveRange(documents);
            await _db.SaveChangesAsync(ct);
        }

        private string GetRootPath()
        {
            if (string.IsNullOrWhiteSpace(_options.RootPath))
            {
                throw new InvalidOperationException("Document storage is not configured.");
            }

            return Path.GetFullPath(Path.IsPathRooted(_options.RootPath)
                ? _options.RootPath
                : Path.Combine(Directory.GetCurrentDirectory(), _options.RootPath));
        }

        private string GetStoredFilePath(string relativePath)
        {
            var rootPath = GetRootPath();
            var fullPath = Path.GetFullPath(Path.Combine(rootPath, relativePath.Replace('/', Path.DirectorySeparatorChar)));
            if (!fullPath.StartsWith(rootPath, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("The stored document path is invalid.");
            }

            return fullPath;
        }

        private static DateTime NormalizeMonth(DateTime value)
        {
            return new DateTime(value.Year, value.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        }

        private static DateTime GetDocumentMonth(
            IReadOnlyList<string> pathSegments,
            DateTime fallback)
        {
            if (pathSegments.Count > 3 &&
                int.TryParse(pathSegments[2], NumberStyles.None, CultureInfo.InvariantCulture, out var year) &&
                DateTime.TryParseExact(
                    pathSegments[3],
                    "MMMM",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out var parsedMonth))
            {
                return new DateTime(
                    year,
                    parsedMonth.Month,
                    1,
                    0,
                    0,
                    0,
                    DateTimeKind.Utc);
            }

            return new DateTime(
                fallback.Year,
                fallback.Month,
                1,
                0,
                0,
                0,
                DateTimeKind.Utc);
        }

        private static string FormatProvider(string provider) => provider switch
        {
            "CapitecBank" => "Capitec Bank",
            "DiscoveryBank" => "Discovery Bank",
            "VolkswagenFinancialServices" => "Volkswagen Financial Services",
            _ => provider
        };

        private static string NormalizeProvider(string provider)
        {
            var value = provider.Trim();
            return value.ToLowerInvariant() switch
            {
                "capitec" or "capitecbank" or "capitec bank" => "CapitecBank",
                "discovery" or "discoverybank" or "discovery bank" => "DiscoveryBank",
                "sage" => "Sage",
                "volkswagen-financial-services" => "VolkswagenFinancialServices",
                _ => SanitizePathSegment(value)
            };
        }

        private static string SanitizePathSegment(string value)
        {
            var builder = new StringBuilder(value.Length);
            foreach (var character in value)
            {
                if (char.IsLetterOrDigit(character))
                {
                    builder.Append(character);
                }
            }

            return builder.Length == 0 ? "Unknown" : builder.ToString();
        }

        private static string SanitizeFileName(string fileName, DocumentType documentType)
        {
            var value = Path.GetFileName(fileName);
            if (string.IsNullOrWhiteSpace(value))
            {
                value = documentType switch
                {
                    DocumentType.PaySlip => "payslip.pdf",
                    DocumentType.TransactionFile => "transactions.csv",
                    _ => "statement.pdf"
                };
            }

            foreach (var invalid in Path.GetInvalidFileNameChars())
            {
                value = value.Replace(invalid, '_');
            }

            return value;
        }

        private static string GetAvailableFileName(string folder, string fileName)
        {
            var baseName = Path.GetFileNameWithoutExtension(fileName);
            var extension = Path.GetExtension(fileName);
            var candidate = fileName;
            var counter = 2;

            while (File.Exists(Path.Combine(folder, candidate)))
            {
                candidate = $"{baseName}{counter}{extension}";
                counter++;
            }

            return candidate;
        }

        private static string NormalizeContentType(string? contentType, string fileName)
        {
            var extensionContentType = Path.GetExtension(fileName).ToLowerInvariant() switch
            {
                ".pdf" => PdfContentType,
                ".csv" => CsvContentType,
                _ => null
            };
            if (extensionContentType != null)
            {
                return extensionContentType;
            }

            return string.IsNullOrWhiteSpace(contentType)
                ? "application/octet-stream"
                : contentType;
        }
    }
}
