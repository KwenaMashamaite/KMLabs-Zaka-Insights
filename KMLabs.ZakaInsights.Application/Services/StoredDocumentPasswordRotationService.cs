using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Options;
using KMLabs.ZakaInsights.Application.Security;
using KMLabs.ZakaInsights.DataAccess.Documents.Context;
using KMLabs.ZakaInsights.DataAccess.Documents.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace KMLabs.ZakaInsights.Application.Services
{
    /// <inheritdoc />
    internal sealed class StoredDocumentPasswordRotationService : IStoredDocumentPasswordRotationService
    {
        private readonly DocumentsDbContext _db;
        private readonly ICurrentUserContext _currentUser;
        private readonly IStoredDocumentProtector _protector;
        private readonly IStoredDocumentPasswordProtector _passwordProtector;
        private readonly DocumentStorageOptions _options;
        private readonly ILogger<StoredDocumentPasswordRotationService> _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="StoredDocumentPasswordRotationService"/> class.
        /// </summary>
        /// <param name="db">The document metadata context.</param>
        /// <param name="currentUser">The signed-in user context.</param>
        /// <param name="protector">The retained-document protector.</param>
        /// <param name="passwordProtector">The service that protects per-document password metadata.</param>
        /// <param name="options">The document storage options.</param>
        /// <param name="logger">The logger used for missing-file and reprotection diagnostics.</param>
        public StoredDocumentPasswordRotationService(
            DocumentsDbContext db,
            ICurrentUserContext currentUser,
            IStoredDocumentProtector protector,
            IStoredDocumentPasswordProtector passwordProtector,
            IOptions<DocumentStorageOptions> options,
            ILogger<StoredDocumentPasswordRotationService> logger)
        {
            _db = db;
            _currentUser = currentUser;
            _protector = protector;
            _passwordProtector = passwordProtector;
            _options = options.Value;
            _logger = logger;
        }

        /// <inheritdoc />
        public async Task RotateAsync(
            string? currentPassword,
            string newPassword,
            bool reprotectExistingDocuments,
            CancellationToken ct = default)
        {
            var documents = await _db.Documents
                .Where(document => document.UserId == _currentUser.UserId)
                .ToListAsync(ct);
            if (documents.Count == 0)
                return;

            if (!reprotectExistingDocuments)
            {
                if (currentPassword == null)
                    throw new InvalidOperationException(
                        "Existing documents must be protected when setting a document password for the first time.");

                foreach (var document in documents.Where(document => document.ProtectedPassword == null))
                    document.ProtectedPassword = _passwordProtector.Protect(currentPassword);

                await _db.SaveChangesAsync(ct);
                return;
            }

            var rootPath = GetRootPath();
            var preparedFiles = new List<PreparedDocument>();

            try
            {
                foreach (var document in documents)
                {
                    ct.ThrowIfCancellationRequested();
                    var originalPath = GetStoredFilePath(rootPath, document.RelativePath);
                    if (!File.Exists(originalPath))
                    {
                        if (document.ProtectedPassword == null && currentPassword != null)
                            document.ProtectedPassword = _passwordProtector.Protect(currentPassword);

                        _logger.LogWarning(
                            "Skipped password reprotection for missing stored document {DocumentId}.",
                            document.Id);
                        continue;
                    }

                    var content = await File.ReadAllBytesAsync(originalPath, ct);
                    var documentPassword = document.ProtectedPassword == null
                        ? currentPassword
                        : _passwordProtector.Unprotect(document.ProtectedPassword);
                    var protectedContent = _protector.Reprotect(
                        content,
                        document.ContentType,
                        documentPassword,
                        newPassword,
                        ct);
                    var temporaryPath = $"{originalPath}.{Guid.NewGuid():N}.reprotect";
                    await File.WriteAllBytesAsync(temporaryPath, protectedContent, ct);
                    preparedFiles.Add(new PreparedDocument(
                        document,
                        originalPath,
                        temporaryPath,
                        $"{originalPath}.{Guid.NewGuid():N}.backup",
                        document.ProtectedPassword,
                        document.SizeBytes,
                        protectedContent.LongLength));
                }

                try
                {
                    foreach (var preparedFile in preparedFiles)
                    {
                        File.Move(preparedFile.Original, preparedFile.Backup);
                        File.Move(preparedFile.Temporary, preparedFile.Original);
                        preparedFile.Document.ProtectedPassword =
                            _passwordProtector.Protect(newPassword);
                        preparedFile.Document.SizeBytes = preparedFile.ProtectedSize;
                    }

                    await _db.SaveChangesAsync(ct);
                }
                catch
                {
                    foreach (var preparedFile in preparedFiles.AsEnumerable().Reverse())
                    {
                        if (!File.Exists(preparedFile.Backup))
                            continue;

                        if (File.Exists(preparedFile.Original))
                            File.Delete(preparedFile.Original);
                        File.Move(preparedFile.Backup, preparedFile.Original);
                    }

                    foreach (var preparedFile in preparedFiles)
                    {
                        preparedFile.Document.ProtectedPassword =
                            preparedFile.PreviousProtectedPassword;
                        preparedFile.Document.SizeBytes = preparedFile.PreviousSize;
                    }

                    throw;
                }
            }
            finally
            {
                foreach (var preparedFile in preparedFiles)
                {
                    if (File.Exists(preparedFile.Temporary))
                        File.Delete(preparedFile.Temporary);
                    if (File.Exists(preparedFile.Backup))
                        File.Delete(preparedFile.Backup);
                }
            }
        }

        private string GetRootPath()
        {
            if (string.IsNullOrWhiteSpace(_options.RootPath))
                throw new InvalidOperationException("Document storage is not configured.");

            return Path.GetFullPath(Path.IsPathRooted(_options.RootPath)
                ? _options.RootPath
                : Path.Combine(Directory.GetCurrentDirectory(), _options.RootPath));
        }

        private static string GetStoredFilePath(string rootPath, string relativePath)
        {
            var fullPath = Path.GetFullPath(
                Path.Combine(rootPath, relativePath.Replace('/', Path.DirectorySeparatorChar)));
            if (!fullPath.StartsWith(rootPath, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("The stored document path is invalid.");

            return fullPath;
        }

        private sealed record PreparedDocument(
            Document Document,
            string Original,
            string Temporary,
            string Backup,
            string? PreviousProtectedPassword,
            long PreviousSize,
            long ProtectedSize);
    }
}
