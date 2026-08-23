using AutoMapper;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Mapping;
using KMLabs.ZakaInsights.Application.Security;
using KMLabs.ZakaInsights.Application.Services;
using KMLabs.ZakaInsights.DataAccess.Interfaces;
using KMLabs.ZakaInsights.DataAccess.Salary.Context;
using KMLabs.ZakaInsights.DataAccess.Salary.Enums;
using KMLabs.ZakaInsights.DocumentsImporter.PaySlips.Core.Enums;
using KMLabs.ZakaInsights.DocumentsImporter.PaySlips.Interfaces;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using PaySlipEntity = KMLabs.ZakaInsights.DataAccess.Salary.Entities.PaySlip;
using PaySlipItemEntity = KMLabs.ZakaInsights.DataAccess.Salary.Entities.PaySlipItem;

namespace KMLabs.ZakaInsights.Application.Tests.Services;

public sealed class SalaryServiceTests
{
    private const string CurrentUserId = "current-user";

    private SqliteConnection _connection = null!;
    private SalaryDbContext _db = null!;
    private RecordingPaySlipImportService _paySlipImportService = null!;
    private IDocumentService _documentService = null!;
    private SalaryService _service = null!;

    [SetUp]
    public async Task SetUp()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        await _connection.OpenAsync();

        var options = new DbContextOptionsBuilder<SalaryDbContext>()
            .UseSqlite(_connection)
            .Options;

        _db = new SalaryDbContext(options, new PassthroughDataEncryptor());
        await _db.Database.EnsureCreatedAsync();

        _paySlipImportService = new RecordingPaySlipImportService();
        _documentService = Substitute.For<IDocumentService>();
        _documentService
            .GetAvailableIdsAsync(
                Arg.Any<IReadOnlyCollection<int>>(),
                Arg.Any<CancellationToken>())
            .Returns(call => new HashSet<int>(((IReadOnlyCollection<int>)call[0])));
        var mapperConfiguration = new MapperConfiguration(
            configuration => configuration.AddProfile<SalaryMappingProfile>(),
            NullLoggerFactory.Instance);

        _service = new SalaryService(
            _db,
            _paySlipImportService,
            new TestCurrentUserContext(CurrentUserId),
            mapperConfiguration.CreateMapper(),
            _documentService);
    }

    [TearDown]
    public async Task TearDown()
    {
        await _db.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [Test]
    public async Task ImportPaySlipAsync_DelegatesParsedProviderAndCurrentUser()
    {
        await using var stream = new MemoryStream([1, 2, 3]);
        using var cancellationSource = new CancellationTokenSource();
        _paySlipImportService.Result = 42;

        var result = await _service.ImportPaySlipAsync(
            stream,
            "sage",
            cancellationSource.Token);

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.EqualTo(42));
            Assert.That(_paySlipImportService.Provider, Is.EqualTo(PaySlipProvider.Sage));
            Assert.That(_paySlipImportService.Stream, Is.SameAs(stream));
            Assert.That(_paySlipImportService.UserId, Is.EqualTo(CurrentUserId));
            Assert.That(_paySlipImportService.CancellationToken, Is.EqualTo(cancellationSource.Token));
        });
    }

    [Test]
    public void ImportPaySlipAsync_ThrowsForUnsupportedProvider()
    {
        using var stream = new MemoryStream();

        var exception = Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.ImportPaySlipAsync(stream, "unsupported"));

        Assert.Multiple(() =>
        {
            Assert.That(exception!.Message, Is.EqualTo("Payslip provider is not supported."));
            Assert.That(_paySlipImportService.CallCount, Is.Zero);
        });
    }

    [Test]
    public async Task GetPaySlipsAsync_ReturnsCurrentUsersPaySlipsNewestFirst()
    {
        _db.PaySlips.AddRange(
            CreatePaySlip(1, CurrentUserId, "Sage", new DateTime(2026, 5, 1)),
            CreatePaySlip(2, CurrentUserId, "Sage", new DateTime(2026, 7, 1)),
            CreatePaySlip(3, "another-user", "Sage", new DateTime(2026, 8, 1)));
        await _db.SaveChangesAsync();

        var result = await _service.GetPaySlipsAsync(null);

        Assert.That(result.Select(paySlip => paySlip.Id), Is.EqualTo(new[] { 2, 1 }));
    }

    [Test]
    public async Task GetPaySlipsAsync_WhenStoredDocumentIsUnavailable_ClearsDocumentReference()
    {
        _db.PaySlips.AddRange(
            CreatePaySlip(
                1,
                CurrentUserId,
                "Sage",
                new DateTime(2026, 6, 1),
                documentId: 71),
            CreatePaySlip(
                2,
                CurrentUserId,
                "Sage",
                new DateTime(2026, 7, 1),
                documentId: 72));
        await _db.SaveChangesAsync();
        _documentService
            .GetAvailableIdsAsync(
                Arg.Any<IReadOnlyCollection<int>>(),
                Arg.Any<CancellationToken>())
            .Returns(new HashSet<int> { 72 });

        var result = await _service.GetPaySlipsAsync(null);

        Assert.Multiple(() =>
        {
            Assert.That(result.Single(paySlip => paySlip.Id == 1).DocumentId, Is.Null);
            Assert.That(result.Single(paySlip => paySlip.Id == 2).DocumentId, Is.EqualTo(72));
        });
        await _documentService.Received(1).GetAvailableIdsAsync(
            Arg.Is<IReadOnlyCollection<int>>(ids =>
                ids.Count == 2 &&
                ids.Contains(71) &&
                ids.Contains(72)),
            Arg.Any<CancellationToken>());
    }

    [TestCase("  SaGe  ", 1)]
    [TestCase("BONUS", 2)]
    [TestCase("medical aid", 3)]
    public async Task GetPaySlipsAsync_FiltersByProviderOrItemText(
        string search,
        int expectedPaySlipId)
    {
        _db.PaySlips.AddRange(
            CreatePaySlip(1, CurrentUserId, "Sage", new DateTime(2026, 4, 1)),
            CreatePaySlip(
                2,
                CurrentUserId,
                "Other",
                new DateTime(2026, 5, 1),
                "Performance Bonus"),
            CreatePaySlip(
                3,
                CurrentUserId,
                "Other",
                new DateTime(2026, 6, 1),
                "Deduction",
                "Medical Aid"));
        await _db.SaveChangesAsync();

        var result = await _service.GetPaySlipsAsync(search);

        Assert.That(result.Select(paySlip => paySlip.Id), Is.EqualTo(new[] { expectedPaySlipId }));
    }

    [Test]
    public async Task GetPaySlipAsync_ReturnsLatestCurrentUserPaySlipForMonth()
    {
        _db.PaySlips.AddRange(
            CreatePaySlip(
                1,
                CurrentUserId,
                "Sage",
                new DateTime(2026, 7, 1),
                uploadedAtUtc: new DateTime(2026, 7, 20, 8, 0, 0, DateTimeKind.Utc)),
            CreatePaySlip(
                2,
                CurrentUserId,
                "Other",
                new DateTime(2026, 7, 15),
                uploadedAtUtc: new DateTime(2026, 7, 21, 8, 0, 0, DateTimeKind.Utc)),
            CreatePaySlip(
                3,
                "another-user",
                "Latest",
                new DateTime(2026, 7, 1),
                uploadedAtUtc: new DateTime(2026, 7, 22, 8, 0, 0, DateTimeKind.Utc)));
        await _db.SaveChangesAsync();

        var result = await _service.GetPaySlipAsync(new DateTime(2026, 7, 31));

        Assert.That(result?.Id, Is.EqualTo(2));
    }

    [Test]
    public async Task GetPaySlipAsync_ReturnsNullWhenMonthHasNotBeenImported()
    {
        _db.PaySlips.Add(CreatePaySlip(1, CurrentUserId, "Sage", new DateTime(2026, 6, 1)));
        await _db.SaveChangesAsync();

        var result = await _service.GetPaySlipAsync(new DateTime(2026, 7, 1));

        Assert.That(result, Is.Null);
    }

    [Test]
    public async Task DeletePaySlipAsync_DeletesOnlyPaySlipOwnedByCurrentUser()
    {
        _db.PaySlips.AddRange(
            CreatePaySlip(1, CurrentUserId, "Sage", new DateTime(2026, 6, 1)),
            CreatePaySlip(2, "another-user", "Sage", new DateTime(2026, 7, 1)));
        await _db.SaveChangesAsync();
        _db.ChangeTracker.Clear();

        await _service.DeletePaySlipAsync(1);
        await _service.DeletePaySlipAsync(2);

        var remainingIds = await _db.PaySlips
            .AsNoTracking()
            .Select(paySlip => paySlip.Id)
            .ToListAsync();

        Assert.That(remainingIds, Is.EqualTo(new[] { 2 }));
    }

    private static PaySlipEntity CreatePaySlip(
        int id,
        string userId,
        string provider,
        DateTime salaryMonth,
        string? itemName = null,
        string? itemDescription = null,
        DateTime? uploadedAtUtc = null,
        int? documentId = null)
    {
        var paySlip = new PaySlipEntity
        {
            Id = id,
            UserId = userId,
            Provider = provider,
            SalaryMonth = salaryMonth,
            CostToCompany = 120m,
            GrossPay = 100m,
            TotalDeductions = 20m,
            NettPay = 80m,
            UploadedAtUtc = uploadedAtUtc ?? salaryMonth.AddDays(20),
            DocumentId = documentId
        };

        if (itemName is not null)
        {
            paySlip.Items.Add(new PaySlipItemEntity
            {
                PaySlipItemTypeId = PaySlipItemType.Earnings,
                Name = itemName,
                Description = itemDescription,
                Amount = 10m
            });
        }

        return paySlip;
    }

    private sealed class TestCurrentUserContext(string userId) : ICurrentUserContext
    {
        public string UserId { get; } = userId;
    }

    private sealed class RecordingPaySlipImportService : IPaySlipImportService
    {
        public int Result { get; set; }

        public int CallCount { get; private set; }

        public PaySlipProvider? Provider { get; private set; }

        public Stream? Stream { get; private set; }

        public string? UserId { get; private set; }

        public CancellationToken CancellationToken { get; private set; }

        public Task<int> ImportAsync(
            PaySlipProvider provider,
            Stream stream,
            string userId,
            CancellationToken ct = default)
        {
            CallCount++;
            Provider = provider;
            Stream = stream;
            UserId = userId;
            CancellationToken = ct;
            return Task.FromResult(Result);
        }
    }

    private sealed class PassthroughDataEncryptor : IDataEncryptor
    {
        public string? Protect(string? plaintext, string purpose) => plaintext;

        public string? Unprotect(string? storedValue, string purpose) => storedValue;

        public string CreateLookup(string normalizedValue, string purpose) => normalizedValue;

        public IReadOnlyCollection<string> CreateLookupCandidates(string normalizedValue, string purpose) =>
            [normalizedValue];
    }
}
