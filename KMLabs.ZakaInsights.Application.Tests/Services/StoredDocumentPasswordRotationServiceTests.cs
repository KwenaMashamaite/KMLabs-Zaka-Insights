using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Options;
using KMLabs.ZakaInsights.Application.Security;
using KMLabs.ZakaInsights.Application.Services;
using KMLabs.ZakaInsights.DataAccess.Documents.Context;
using KMLabs.ZakaInsights.DataAccess.Documents.Entities;
using KMLabs.ZakaInsights.DataAccess.Documents.Enums;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute;

namespace KMLabs.ZakaInsights.Application.Tests.Services;

public sealed class StoredDocumentPasswordRotationServiceTests
{
    private SqliteConnection _connection = null!;
    private DocumentsDbContext _db = null!;
    private IStoredDocumentProtector _protector = null!;
    private IStoredDocumentPasswordProtector _passwordProtector = null!;
    private string _rootPath = null!;
    private StoredDocumentPasswordRotationService _service = null!;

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

        _rootPath = Path.Combine(
            TestContext.CurrentContext.WorkDirectory,
            "document-rotation-tests",
            Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_rootPath);

        var currentUser = Substitute.For<ICurrentUserContext>();
        currentUser.UserId.Returns("current-user");
        _protector = Substitute.For<IStoredDocumentProtector>();
        _passwordProtector = Substitute.For<IStoredDocumentPasswordProtector>();
        _service = new StoredDocumentPasswordRotationService(
            _db,
            currentUser,
            _protector,
            _passwordProtector,
            Microsoft.Extensions.Options.Options.Create(
                new DocumentStorageOptions { RootPath = _rootPath }),
            NullLogger<StoredDocumentPasswordRotationService>.Instance);
    }

    [TearDown]
    public async Task TearDown()
    {
        await _db.DisposeAsync();
        await _connection.DisposeAsync();
        if (Directory.Exists(_rootPath))
        {
            Directory.Delete(_rootPath, recursive: true);
        }
    }

    [Test]
    public void RotateAsync_FirstPasswordWithoutReprotection_ThrowsWhenDocumentsExist()
    {
        _db.Documents.Add(CreateDocument(1, "current-user", null));
        _db.SaveChanges();

        var exception = Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.RotateAsync(null, "new", false));

        Assert.That(
            exception!.Message,
            Is.EqualTo(
                "Existing documents must be protected when setting a document password for the first time."));
    }

    [Test]
    public async Task RotateAsync_WithoutReprotection_RecordsCurrentPasswordForLegacyDocuments()
    {
        _db.Documents.AddRange(
            CreateDocument(1, "current-user", null),
            CreateDocument(2, "current-user", "already-protected"),
            CreateDocument(3, "another-user", null));
        await _db.SaveChangesAsync();
        _passwordProtector.Protect("current").Returns("protected-current");

        await _service.RotateAsync("current", "new", false);

        Assert.Multiple(() =>
        {
            Assert.That(_db.Documents.Find(1)!.ProtectedPassword, Is.EqualTo("protected-current"));
            Assert.That(_db.Documents.Find(2)!.ProtectedPassword, Is.EqualTo("already-protected"));
            Assert.That(_db.Documents.Find(3)!.ProtectedPassword, Is.Null);
        });
    }

    [Test]
    public async Task RotateAsync_ReprotectsCurrentUsersFileAndUpdatesMetadata()
    {
        var path = Path.Combine(_rootPath, "document.csv");
        await File.WriteAllBytesAsync(path, [1, 2]);
        _db.Documents.Add(CreateDocument(1, "current-user", "protected-old"));
        await _db.SaveChangesAsync();
        _passwordProtector.Unprotect("protected-old").Returns("old");
        _passwordProtector.Protect("new").Returns("protected-new");
        _protector.Reprotect(
                Arg.Any<byte[]>(),
                "text/csv",
                "old",
                "new",
                Arg.Any<CancellationToken>())
            .Returns([8, 9, 10]);

        await _service.RotateAsync("ignored", "new", true);

        var document = await _db.Documents.SingleAsync();
        Assert.Multiple(() =>
        {
            Assert.That(File.ReadAllBytes(path), Is.EqualTo(new byte[] { 8, 9, 10 }));
            Assert.That(document.ProtectedPassword, Is.EqualTo("protected-new"));
            Assert.That(document.SizeBytes, Is.EqualTo(3));
        });
    }

    private static Document CreateDocument(
        int id,
        string userId,
        string? protectedPassword) =>
        new()
        {
            Id = id,
            UserId = userId,
            DocumentType = DocumentType.TransactionFile,
            OriginalFileName = "document.csv",
            StoredFileName = "document.csv",
            ContentType = "text/csv",
            SizeBytes = 2,
            RelativePath = "document.csv",
            ProtectedPassword = protectedPassword,
            CreatedAtUtc = DateTime.UtcNow
        };
}
