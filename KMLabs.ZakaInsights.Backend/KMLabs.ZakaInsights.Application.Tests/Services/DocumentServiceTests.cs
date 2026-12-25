using KMLabs.ZakaInsights.Application.Exceptions;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Options;
using KMLabs.ZakaInsights.Application.Security;
using KMLabs.ZakaInsights.Application.Services;
using CapitecAccount = KMLabs.ZakaInsights.DataAccess.Banks.Capitec.Entities.Account;
using CapitecAccountType = KMLabs.ZakaInsights.DataAccess.Banks.Capitec.Entities.AccountType;
using CapitecStatement = KMLabs.ZakaInsights.DataAccess.Banks.Capitec.Entities.Statement;
using KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Entities;
using KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Context;
using KMLabs.ZakaInsights.DataAccess.Documents.Context;
using KMLabs.ZakaInsights.DataAccess.Documents.Entities;
using KMLabs.ZakaInsights.DataAccess.Documents.Enums;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute;

namespace KMLabs.ZakaInsights.Application.Tests.Services;

public sealed class DocumentServiceTests
{
    private const string CurrentUserId = "current-user";

    private SqliteConnection _connection = null!;
    private SqliteConnection _capitecConnection = null!;
    private SqliteConnection _discoveryConnection = null!;
    private DocumentsDbContext _db = null!;
    private CapitecBankDbContext _capitecDb = null!;
    private DiscoveryBankDbContext _discoveryDb = null!;
    private IUserSettingsService _settings = null!;
    private IStoredDocumentProtector _protector = null!;
    private IStoredDocumentPasswordProtector _passwordProtector = null!;
    private string _rootPath = null!;
    private DocumentService _service = null!;

    [SetUp]
    public async Task SetUp()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        await _connection.OpenAsync();
        _db = new DocumentsDbContext(
            new DbContextOptionsBuilder<DocumentsDbContext>()
                .UseSqlite(_connection)
                .Options);
        await _db.Database.EnsureCreatedAsync();
        _capitecConnection = new SqliteConnection("Data Source=:memory:");
        await _capitecConnection.OpenAsync();
        _capitecDb = new CapitecBankDbContext(
            new DbContextOptionsBuilder<CapitecBankDbContext>()
                .UseSqlite(_capitecConnection)
                .Options,
            new TestDataEncryptor());
        await _capitecDb.Database.EnsureCreatedAsync();
        _discoveryConnection = new SqliteConnection("Data Source=:memory:");
        await _discoveryConnection.OpenAsync();
        _discoveryDb = new DiscoveryBankDbContext(
            new DbContextOptionsBuilder<DiscoveryBankDbContext>()
                .UseSqlite(_discoveryConnection)
                .Options,
            new TestDataEncryptor());
        await _discoveryDb.Database.EnsureCreatedAsync();

        _rootPath = Path.Combine(
            TestContext.CurrentContext.WorkDirectory,
            "document-service-tests",
            Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_rootPath);

        _settings = Substitute.For<IUserSettingsService>();
        _protector = Substitute.For<IStoredDocumentProtector>();
        _passwordProtector = Substitute.For<IStoredDocumentPasswordProtector>();
        _settings.GetDocumentPasswordAsync(Arg.Any<CancellationToken>())
            .Returns("secret");
        _protector.Protect(
                Arg.Any<byte[]>(),
                Arg.Any<string>(),
                Arg.Any<string>(),
                Arg.Any<CancellationToken>())
            .Returns(call => ((byte[])call[0]).Concat(new byte[] { 99 }).ToArray());
        _protector.PrepareForDownload(
                Arg.Any<byte[]>(),
                Arg.Any<string>(),
                Arg.Any<string>(),
                Arg.Any<CancellationToken>())
            .Returns(call => ((byte[])call[0])[..^1]);
        _passwordProtector.Protect("secret").Returns("protected-secret");
        _passwordProtector.Unprotect("protected-secret").Returns("secret");

        var currentUser = Substitute.For<ICurrentUserContext>();
        currentUser.UserId.Returns(CurrentUserId);
        _service = new DocumentService(
            _db,
            _capitecDb,
            _discoveryDb,
            currentUser,
            _settings,
            _protector,
            _passwordProtector,
            Microsoft.Extensions.Options.Options.Create(
                new DocumentStorageOptions { RootPath = _rootPath }),
            NullLogger<DocumentService>.Instance);
    }

    [TearDown]
    public async Task TearDown()
    {
        await _db.DisposeAsync();
        await _connection.DisposeAsync();
        await _capitecDb.DisposeAsync();
        await _capitecConnection.DisposeAsync();
        await _discoveryDb.DisposeAsync();
        await _discoveryConnection.DisposeAsync();
        if (Directory.Exists(_rootPath))
        {
            Directory.Delete(_rootPath, recursive: true);
        }
    }

    [Test]
    public async Task ProtectGeneratedAsync_WithoutStorageDirectory_ReturnsProtectedBytesWithoutCreatingArchive()
    {
        Directory.Delete(_rootPath);
        await using var content = new MemoryStream([1, 2, 3]);

        var file = await _service.ProtectGeneratedAsync(content, "budget.pdf", "application/pdf");

        Assert.Multiple(() =>
        {
            Assert.That(file.Content, Is.EqualTo(new byte[] { 1, 2, 3, 99 }));
            Assert.That(file.FileName, Is.EqualTo("budget.pdf"));
            Assert.That(Directory.Exists(_rootPath), Is.False);
        });
        Assert.That(await _db.Documents.CountAsync(), Is.Zero);
    }

    [Test]
    public async Task SaveAsync_ProtectsContentAndPersistsNormalizedMetadata()
    {
        await using var content = new MemoryStream([1, 2, 3]);

        var id = await _service.SaveAsync(
            content,
            "../statement.pdf",
            null,
            DocumentType.Statement,
            "Statements",
            "capitec bank",
            new DateTime(2026, 7, 26));

        var document = await _db.Documents.SingleAsync(item => item.Id == id);
        var storedPath = Path.Combine(
            _rootPath,
            document.RelativePath.Replace('/', Path.DirectorySeparatorChar));

        Assert.Multiple(() =>
        {
            Assert.That(document.UserId, Is.EqualTo(CurrentUserId));
            Assert.That(document.OriginalFileName, Is.EqualTo("statement.pdf"));
            Assert.That(document.ContentType, Is.EqualTo("application/pdf"));
            Assert.That(document.RelativePath, Does.StartWith("Statements/CapitecBank/2026/July/"));
            Assert.That(document.ProtectedPassword, Is.EqualTo("protected-secret"));
            Assert.That(File.ReadAllBytes(storedPath), Is.EqualTo(new byte[] { 1, 2, 3, 99 }));
        });
    }

    [Test]
    public void SaveAsync_WhenPasswordIsMissing_ThrowsWithoutWritingMetadata()
    {
        _settings.GetDocumentPasswordAsync(Arg.Any<CancellationToken>())
            .Returns((string?)null);
        using var content = new MemoryStream([1]);

        Assert.ThrowsAsync<DocumentPasswordRequiredException>(
            () => _service.SaveAsync(
                content,
                "statement.pdf",
                "application/pdf",
                DocumentType.Statement,
                "Statements",
                "Capitec",
                DateTime.Today));
        Assert.That(_db.Documents.Count(), Is.Zero);
    }

    [Test]
    public async Task SaveGeneratedAsync_WithExistingStorageKey_ReturnsExistingDocument()
    {
        _db.Documents.Add(CreateDocument(17, CurrentUserId, "existing.pdf", "generated-key"));
        await _db.SaveChangesAsync();
        using var content = new MemoryStream([1]);

        var result = await _service.SaveGeneratedAsync(
            content,
            "new.pdf",
            "application/pdf",
            DocumentType.BudgetDocument,
            "Budgets",
            "Standard",
            DateTime.Today,
            "generated-key");

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.EqualTo(17));
            Assert.That(_db.Documents.Count(), Is.EqualTo(1));
        });
        _protector.DidNotReceive().Protect(
            Arg.Any<byte[]>(),
            Arg.Any<string>(),
            Arg.Any<string>(),
            Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task SaveGeneratedAsync_WithBudgetDocument_StoresInAnnualFolder()
    {
        await using var content = new MemoryStream([1, 2, 3]);

        var id = await _service.SaveGeneratedAsync(
            content,
            "ZakaInsights_Budget_Report_June_2026.pdf",
            "application/pdf",
            DocumentType.BudgetDocument,
            "Budgets",
            "Report",
            new DateTime(2026, 6, 1),
            "budget-2026-06");

        var document = await _db.Documents.SingleAsync(item => item.Id == id);
        var storedPath = Path.Combine(
            _rootPath,
            document.RelativePath.Replace('/', Path.DirectorySeparatorChar));

        Assert.Multiple(() =>
        {
            Assert.That(
                document.RelativePath,
                Is.EqualTo("Budgets/2026/ZakaInsights_Budget_Report_June_2026.pdf"));
            Assert.That(document.DocumentType, Is.EqualTo(DocumentType.BudgetDocument));
            Assert.That(document.StorageKey, Is.EqualTo("budget-2026-06"));
            Assert.That(File.ReadAllBytes(storedPath), Is.EqualTo(new byte[] { 1, 2, 3, 99 }));
        });
    }

    [Test]
    public void SaveGeneratedAsync_WithBlankStorageKey_Throws()
    {
        using var content = new MemoryStream();

        var exception = Assert.ThrowsAsync<ArgumentException>(
            () => _service.SaveGeneratedAsync(
                content,
                "budget.pdf",
                "application/pdf",
                DocumentType.BudgetDocument,
                "Budgets",
                "Standard",
                DateTime.Today,
                " "));

        Assert.That(exception!.ParamName, Is.EqualTo("storageKey"));
    }

    [Test]
    public async Task GetAsync_ReturnsPreparedContentForCurrentUser()
    {
        var relativePath = "Statements/Sage/2026/July/payslip.csv";
        var fullPath = Path.Combine(
            _rootPath,
            relativePath.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        await File.WriteAllBytesAsync(fullPath, [7, 8, 99]);
        var document = CreateDocument(5, CurrentUserId, "payslip.csv");
        document.ContentType = "text/csv";
        document.RelativePath = relativePath;
        document.ProtectedPassword = "protected-secret";
        _db.Documents.Add(document);
        await _db.SaveChangesAsync();

        var result = await _service.GetAsync(5);

        Assert.Multiple(() =>
        {
            Assert.That(result.Content, Is.EqualTo(new byte[] { 7, 8 }));
            Assert.That(result.FileName, Is.EqualTo("payslip.csv"));
            Assert.That(result.ContentType, Is.EqualTo("text/csv"));
        });
    }

    [Test]
    public void GetAsync_ForAnotherUsersDocument_ThrowsNotFound()
    {
        _db.Documents.Add(CreateDocument(9, "another-user", "private.pdf"));
        _db.SaveChanges();

        var exception = Assert.ThrowsAsync<KeyNotFoundException>(
            () => _service.GetAsync(9));

        Assert.That(exception!.Message, Is.EqualTo("The selected document could not be found."));
    }

    [Test]
    public async Task GetAsync_WhenStoredFileIsMissing_ThrowsNotFoundWithRecoveryMessage()
    {
        _db.Documents.Add(CreateDocument(10, CurrentUserId, "missing.pdf"));
        await _db.SaveChangesAsync();

        var exception = Assert.ThrowsAsync<KeyNotFoundException>(
            () => _service.GetAsync(10));

        Assert.That(
            exception!.Message,
            Is.EqualTo(
                "The stored document file is no longer available. Re-import the source document to restore it."));
    }

    [Test]
    public async Task GetStoredDocumentsAsync_ReturnsAvailableStatementsAndPaySlipsWithCompleteMetadata()
    {
        var statement = CreateDocument(30, CurrentUserId, "capitec-june.pdf");
        statement.DocumentType = DocumentType.Statement;
        statement.RelativePath = "Statements/CapitecBank/2026/June/capitec-june.pdf";
        statement.CreatedAtUtc = new DateTime(2026, 7, 1, 8, 0, 0, DateTimeKind.Utc);
        var paySlip = CreateDocument(31, CurrentUserId, "sage-july.pdf");
        paySlip.DocumentType = DocumentType.PaySlip;
        paySlip.RelativePath = "PaySlips/Sage/2026/July/sage-july.pdf";
        paySlip.CreatedAtUtc = new DateTime(2026, 7, 25, 8, 0, 0, DateTimeKind.Utc);
        var newerPaySlipForSameMonth = CreateDocument(35, CurrentUserId, "sage-july-reimported.pdf");
        newerPaySlipForSameMonth.DocumentType = DocumentType.PaySlip;
        newerPaySlipForSameMonth.RelativePath =
            "PaySlips/Sage/2026/July/sage-july-reimported.pdf";
        newerPaySlipForSameMonth.CreatedAtUtc =
            new DateTime(2026, 7, 26, 8, 0, 0, DateTimeKind.Utc);
        var transactionFile = CreateDocument(32, CurrentUserId, "transactions.csv");
        transactionFile.DocumentType = DocumentType.TransactionFile;
        transactionFile.RelativePath = "Transactions/DiscoveryBank/2026/July/transactions.csv";
        var anotherUsersDocument = CreateDocument(33, "another-user", "private.pdf");
        var missingDocument = CreateDocument(34, CurrentUserId, "missing.pdf");
        missingDocument.RelativePath = "Statements/DiscoveryBank/2026/August/missing.pdf";
        _db.Documents.AddRange(
            statement,
            paySlip,
            newerPaySlipForSameMonth,
            transactionFile,
            anotherUsersDocument,
            missingDocument);
        await _db.SaveChangesAsync();
        foreach (var document in new[]
                 {
                     statement,
                     paySlip,
                     newerPaySlipForSameMonth,
                     transactionFile,
                     anotherUsersDocument
                 })
        {
            var path = Path.Combine(
                _rootPath,
                document.RelativePath.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            await File.WriteAllBytesAsync(path, [1]);
        }

        var result = await _service.GetStoredDocumentsAsync();

        Assert.That(result, Has.Count.EqualTo(2));
        Assert.Multiple(() =>
        {
            Assert.That(result.Select(document => document.Id), Is.EqualTo(new[] { 35, 30 }));
            Assert.That(result[0].DocumentType, Is.EqualTo(DocumentType.PaySlip));
            Assert.That(result[0].FileName, Is.EqualTo("sage-july-reimported.pdf"));
            Assert.That(result[0].ContentType, Is.EqualTo("application/pdf"));
            Assert.That(result[0].Provider, Is.EqualTo("Sage"));
            Assert.That(result[0].DocumentMonth, Is.EqualTo(
                new DateTime(2026, 7, 1, 0, 0, 0, DateTimeKind.Utc)));
            Assert.That(result[0].CreatedAtUtc, Is.EqualTo(newerPaySlipForSameMonth.CreatedAtUtc));
            Assert.That(result[1].Provider, Is.EqualTo("Capitec Bank"));
        });
    }

    [Test]
    public async Task GetStoredDocumentsAsync_UsesImportedStatementPeriods()
    {
        var capitecDocument = CreateDocument(40, CurrentUserId, "capitec.pdf");
        capitecDocument.DocumentType = DocumentType.Statement;
        capitecDocument.RelativePath = "Statements/CapitecBank/2026/August/capitec.pdf";
        var discoveryDocument = CreateDocument(41, CurrentUserId, "discovery.pdf");
        discoveryDocument.DocumentType = DocumentType.Statement;
        discoveryDocument.RelativePath = "Statements/DiscoveryBank/2026/September/discovery.pdf";
        _db.Documents.AddRange(capitecDocument, discoveryDocument);
        await _db.SaveChangesAsync();
        foreach (var document in new[] { capitecDocument, discoveryDocument })
        {
            var path = Path.Combine(_rootPath, document.RelativePath.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            await File.WriteAllBytesAsync(path, [1]);
        }

        var capitecType = new CapitecAccountType { Id = 1, Name = "Current" };
        var capitecAccount = new CapitecAccount
        {
            Id = 1,
            AccountNumber = "1234567890",
            Name = "Current account",
            UserId = CurrentUserId,
            AccountTypeId = capitecType.Id,
            AccountType = capitecType
        };
        _capitecDb.AccountTypes.Add(capitecType);
        _capitecDb.Accounts.Add(capitecAccount);
        _capitecDb.Statements.Add(new CapitecStatement
        {
            Id = 1,
            Account = capitecAccount,
            DocumentId = capitecDocument.Id,
            FromDate = new DateTime(2026, 7, 4),
            ToDate = new DateTime(2026, 8, 3),
            PrintDate = new DateTime(2026, 8, 4),
            CreatedAtUtc = DateTime.UtcNow
        });
        await _capitecDb.SaveChangesAsync();

        var discoveryAccount = new DiscoveryAccount
        {
            Id = 1,
            AccountNumber = "9876543210",
            Name = "Savings account",
            UserId = CurrentUserId,
            AccountType = KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Enums.DiscoveryAccountType.TransactionAccount
        };
        _discoveryDb.Accounts.Add(discoveryAccount);
        _discoveryDb.TransactionAccountStatements.Add(new DiscoveryTransactionAccountStatement
        {
            Id = 1,
            Account = discoveryAccount,
            Name = "Discovery statement",
            DocumentId = discoveryDocument.Id,
            PeriodFrom = new DateTime(2026, 8, 4),
            PeriodTo = new DateTime(2026, 9, 3),
            StatementDate = new DateTime(2026, 9, 4),
            CreatedAtUtc = DateTime.UtcNow
        });
        await _discoveryDb.SaveChangesAsync();

        var result = await _service.GetStoredDocumentsAsync();

        Assert.Multiple(() =>
        {
            Assert.That(result.Select(document => document.Id), Is.EqualTo(new[] { 41, 40 }));
            Assert.That(result[0].PeriodStart, Is.EqualTo(new DateTime(2026, 8, 4)));
            Assert.That(result[0].PeriodEnd, Is.EqualTo(new DateTime(2026, 9, 3)));
            Assert.That(result[1].PeriodStart, Is.EqualTo(new DateTime(2026, 7, 4)));
            Assert.That(result[1].PeriodEnd, Is.EqualTo(new DateTime(2026, 8, 3)));
            Assert.That(result[0].AccountLastFour, Is.EqualTo("3210"));
            Assert.That(result[0].AccountType, Is.EqualTo("Transaction account"));
            Assert.That(result[1].AccountLastFour, Is.EqualTo("7890"));
            Assert.That(result[1].AccountType, Is.EqualTo("Transaction account"));
        });
    }

    [Test]
    public async Task GetAvailableIdsAsync_ReturnsOnlyCurrentUsersDocumentsWithStoredFiles()
    {
        var availablePath = Path.Combine(_rootPath, "available.pdf");
        var otherUserPath = Path.Combine(_rootPath, "other-user.pdf");
        await File.WriteAllBytesAsync(availablePath, [1]);
        await File.WriteAllBytesAsync(otherUserPath, [2]);
        _db.Documents.AddRange(
            CreateDocument(20, CurrentUserId, "available.pdf"),
            CreateDocument(21, CurrentUserId, "missing.pdf"),
            CreateDocument(22, "another-user", "other-user.pdf"));
        await _db.SaveChangesAsync();

        var result = await _service.GetAvailableIdsAsync([20, 21, 22, 404]);

        Assert.That(result, Is.EquivalentTo(new[] { 20 }));
    }

    [Test]
    public async Task GetByStorageKeyAsync_RemovesStaleGeneratedDocumentMetadata()
    {
        var document = CreateDocument(11, CurrentUserId, "missing.pdf", "stale-key");
        document.DocumentType = DocumentType.BudgetDocument;
        _db.Documents.Add(document);
        await _db.SaveChangesAsync();

        var result = await _service.GetByStorageKeyAsync("stale-key");

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.Null);
            Assert.That(_db.Documents.Count(), Is.Zero);
        });
    }

    [Test]
    public async Task DeleteAsync_DeletesOnlyCurrentUsersMetadataAndFile()
    {
        var ownPath = Path.Combine(_rootPath, "own.pdf");
        var otherPath = Path.Combine(_rootPath, "other.pdf");
        await File.WriteAllBytesAsync(ownPath, [1]);
        await File.WriteAllBytesAsync(otherPath, [2]);
        var ownDocument = CreateDocument(1, CurrentUserId, "own.pdf");
        var otherDocument = CreateDocument(2, "another-user", "other.pdf");
        ownDocument.RelativePath = "own.pdf";
        otherDocument.RelativePath = "other.pdf";
        _db.Documents.AddRange(ownDocument, otherDocument);
        await _db.SaveChangesAsync();

        await _service.DeleteAsync([1, 2]);

        Assert.Multiple(() =>
        {
            Assert.That(File.Exists(ownPath), Is.False);
            Assert.That(File.Exists(otherPath), Is.True);
            Assert.That(_db.Documents.Select(item => item.Id), Is.EqualTo(new[] { 2 }));
        });
    }

    private static Document CreateDocument(
        int id,
        string userId,
        string fileName,
        string? storageKey = null) =>
        new()
        {
            Id = id,
            UserId = userId,
            DocumentType = DocumentType.Statement,
            OriginalFileName = fileName,
            StoredFileName = fileName,
            ContentType = "application/pdf",
            SizeBytes = 1,
            RelativePath = fileName,
            StorageKey = storageKey,
            CreatedAtUtc = DateTime.UtcNow
        };
}
