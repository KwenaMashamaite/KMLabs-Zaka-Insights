using KMLabs.ZakaInsights.Application.Exceptions;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Models;
using KMLabs.ZakaInsights.Application.Security;
using KMLabs.ZakaInsights.Application.Services;
using KMLabs.ZakaInsights.DataAccess.Settings.Context;
using KMLabs.ZakaInsights.DataAccess.Documents.Enums;
using KMLabs.ZakaInsights.DataAccess.Interfaces;
using KMLabs.ZakaInsights.DTOs.Features;
using KMLabs.ZakaInsights.DTOs.Settings;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using NSubstitute;

namespace KMLabs.ZakaInsights.Application.Tests.Services;

public sealed class DocumentRetentionServiceTests
{
    private IFeatureAvailabilityService _features = null!;
    private ICapitecBankService _capitec = null!;
    private IDiscoveryBankService _discovery = null!;
    private ISalaryService _salary = null!;
    private IUserSettingsService _settings = null!;
    private IBenefitsService _benefits = null!;
    private IDocumentService _documents = null!;
    private DocumentRetentionService _service = null!;

    [SetUp]
    public void SetUp()
    {
        _features = Substitute.For<IFeatureAvailabilityService>();
        _features.IsEnabledAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(true);
        _capitec = Substitute.For<ICapitecBankService>();
        _discovery = Substitute.For<IDiscoveryBankService>();
        _salary = Substitute.For<ISalaryService>();
        _settings = Substitute.For<IUserSettingsService>();
        _settings.GetDocumentPasswordStatusAsync(Arg.Any<CancellationToken>())
            .Returns(new DocumentPasswordStatus(false));
        _benefits = Substitute.For<IBenefitsService>();
        _documents = Substitute.For<IDocumentService>();
        _service = new DocumentRetentionService(
            _capitec,
            _discovery,
            _salary,
            _benefits,
            _documents,
            _settings,
            null!,
            null!,
            null!,
            Substitute.For<ICurrentUserContext>(),
            _features);
    }

    [TestCase(false)]
    [TestCase(true)]
    public void ImportCapitecStatementAsync_WithoutPassword_ThrowsBeforeImport(bool retentionEnabled)
    {
        _features.IsEnabledAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(retentionEnabled);
        AssertPasswordRequired(
            stream => _service.ImportCapitecStatementAsync(
                stream,
                "statement.pdf",
                "application/pdf"));
    }

    [TestCase(false)]
    [TestCase(true)]
    public void ImportDiscoveryStatementAsync_WithoutPassword_ThrowsBeforeImport(bool retentionEnabled)
    {
        _features.IsEnabledAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(retentionEnabled);
        AssertPasswordRequired(
            stream => _service.ImportDiscoveryStatementAsync(
                stream,
                "statement.pdf",
                "application/pdf"));
    }

    [TestCase(false)]
    [TestCase(true)]
    public void ImportDiscoveryTransactionsAsync_WithoutPassword_ThrowsBeforeImport(bool retentionEnabled)
    {
        _features.IsEnabledAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(retentionEnabled);
        AssertPasswordRequired(
            stream => _service.ImportDiscoveryTransactionsAsync(
                stream,
                "transactions.csv",
                "text/csv"));
    }

    [TestCase(false)]
    [TestCase(true)]
    public void ImportPaySlipAsync_WithoutPassword_ThrowsBeforeImport(bool retentionEnabled)
    {
        _features.IsEnabledAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(retentionEnabled);
        AssertPasswordRequired(
            stream => _service.ImportPaySlipAsync(
                stream,
                "Sage",
                "payslip.pdf",
                "application/pdf"));
    }

    [TestCase(false)]
    [TestCase(true)]
    public void ImportBenefitAsync_WithoutPassword_ThrowsBeforeImport(bool retentionEnabled)
    {
        _features.IsEnabledAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(retentionEnabled);
        AssertPasswordRequired(
            stream => _service.ImportBenefitAsync(
                stream,
                "PetrolCard",
                "StandardBank",
                "statement.pdf",
                "application/pdf"));
    }

    [Test]
    public async Task ImportBenefitAsync_WithConfiguredPassword_ImportsRetainsAndLinksSourceDocument()
    {
        var statementMonth = new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc);
        _settings.GetDocumentPasswordStatusAsync(Arg.Any<CancellationToken>())
            .Returns(new DocumentPasswordStatus(true));
        _benefits.ImportAsync(
                Arg.Any<Stream>(),
                "PetrolCard",
                "StandardBank",
                Arg.Any<CancellationToken>())
            .Returns(new BenefitImportResult(41, statementMonth));
        _documents.SaveAsync(
                Arg.Any<Stream>(),
                "september.pdf",
                "application/pdf",
                DocumentType.BenefitStatement,
                "Benefits",
                "StandardBank",
                statementMonth,
                Arg.Any<CancellationToken>())
            .Returns(73);
        using var content = new MemoryStream([1, 2, 3]);

        await _service.ImportBenefitAsync(
            content,
            "PetrolCard",
            "StandardBank",
            "september.pdf",
            "application/pdf");

        await _benefits.Received(1).ImportAsync(
            Arg.Any<Stream>(),
            "PetrolCard",
            "StandardBank",
            Arg.Any<CancellationToken>());
        await _documents.Received(1).SaveAsync(
            Arg.Any<Stream>(),
            "september.pdf",
            "application/pdf",
            DocumentType.BenefitStatement,
            "Benefits",
            "StandardBank",
            statementMonth,
            Arg.Any<CancellationToken>());
        await _benefits.Received(1).LinkDocumentAsync(
            "PetrolCard",
            "StandardBank",
            41,
            73,
            Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task DisabledRetention_WithDocumentPassword_ImportsEverySourceWithoutStorage()
    {
        _features.IsEnabledAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(false);
        _settings.GetDocumentPasswordStatusAsync(Arg.Any<CancellationToken>())
            .Returns(new DocumentPasswordStatus(true));
        using var statement = new MemoryStream([1]);
        using var discoveryStatement = new MemoryStream([2]);
        using var transactions = new MemoryStream([3]);
        using var payslip = new MemoryStream([4]);
        using var benefit = new MemoryStream([5]);

        await _service.ImportCapitecStatementAsync(statement, "statement.pdf", "application/pdf");
        await _service.ImportDiscoveryStatementAsync(discoveryStatement, "statement.pdf", "application/pdf");
        await _service.ImportDiscoveryTransactionsAsync(transactions, "transactions.csv", "text/csv");
        await _service.ImportPaySlipAsync(payslip, "Sage", "payslip.pdf", "application/pdf");
        await _service.ImportBenefitAsync(benefit, "PetrolCard", "StandardBank", "benefit.pdf", "application/pdf");

        await _capitec.Received(1).ImportStatementAsync(Arg.Any<Stream>(), Arg.Any<CancellationToken>());
        await _discovery.Received(1).ImportStatementAsync(Arg.Any<Stream>(), Arg.Any<CancellationToken>());
        await _discovery.Received(1).ImportTransactionsCsvAsync(Arg.Any<Stream>(), "transactions.csv", Arg.Any<CancellationToken>());
        await _salary.Received(1).ImportPaySlipAsync(Arg.Any<Stream>(), "Sage", Arg.Any<CancellationToken>());
        await _benefits.Received(1).ImportAsync(Arg.Any<Stream>(), "PetrolCard", "StandardBank", Arg.Any<CancellationToken>());
        Assert.That(_documents.ReceivedCalls(), Is.Empty);
        await _benefits.DidNotReceiveWithAnyArgs().LinkDocumentAsync(default!, default!, default, default, default);
        await _settings.Received(5).GetDocumentPasswordStatusAsync(Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task StatementRetentionEnabled_DoesNotEnableTransactionFileRetention()
    {
        _features.IsEnabledAsync(FeatureNames.PersistTransactionImportDocuments, Arg.Any<CancellationToken>()).Returns(false);
        _settings.GetDocumentPasswordStatusAsync(Arg.Any<CancellationToken>())
            .Returns(new DocumentPasswordStatus(true));
        using var transactions = new MemoryStream([1]);
        await _service.ImportDiscoveryTransactionsAsync(transactions, "transactions.csv", "text/csv");
        await _discovery.Received(1).ImportTransactionsCsvAsync(Arg.Any<Stream>(), "transactions.csv", Arg.Any<CancellationToken>());
        _settings.GetDocumentPasswordStatusAsync(Arg.Any<CancellationToken>())
            .Returns(new DocumentPasswordStatus(false));
        AssertPasswordRequired(stream => _service.ImportDiscoveryStatementAsync(stream, "statement.pdf", "application/pdf"));
        Assert.That(_documents.ReceivedCalls(), Is.Empty);
    }

    private static void AssertPasswordRequired(Func<Stream, Task> action)
    {
        using var stream = new MemoryStream([1]);

        Assert.ThrowsAsync<DocumentPasswordRequiredException>(() => action(stream));
    }
}

public sealed class BudgetDocumentDeliverySettingsServiceTests
{
    private SqliteConnection _connection = null!;
    private SettingsDbContext _db = null!;
    private BudgetDocumentDeliveryDefaults _defaults = null!;
    private BudgetDocumentDeliverySettingsService _service = null!;

    [SetUp]
    public async Task SetUp()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        await _connection.OpenAsync();
        _db = new SettingsDbContext(
            new DbContextOptionsBuilder<SettingsDbContext>()
                .UseSqlite(_connection)
                .Options,
            new TestDataEncryptor());
        await _db.Database.EnsureCreatedAsync();

        var currentUser = Substitute.For<ICurrentUserContext>();
        currentUser.UserId.Returns("current-user");
        _defaults = new BudgetDocumentDeliveryDefaults(
            5,
            new TimeOnly(8, 30),
            TimeZoneInfo.Utc);
        _service = new BudgetDocumentDeliverySettingsService(
            _db,
            Substitute.For<IBudgetService>(),
            currentUser,
            _defaults);
    }

    [TearDown]
    public async Task TearDown()
    {
        await _db.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [Test]
    public async Task GetAsync_WithoutSavedSettings_ReturnsConfiguredDefaults()
    {
        var result = await _service.GetAsync();

        Assert.Multiple(() =>
        {
            Assert.That(result.UsesDefaultSchedule, Is.True);
            Assert.That(result.DayOfMonth, Is.EqualTo(5));
            Assert.That(result.RunAt, Is.EqualTo(new TimeOnly(8, 30)));
        });
    }

    [Test]
    public void UpdateAsync_WithCustomScheduleMissingDate_Throws()
    {
        var request = new UpdateBudgetDocumentDeliverySettings(
            false,
            null,
            new TimeOnly(8, 0));

        var exception = Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.UpdateAsync(request));

        Assert.That(exception!.Message, Is.EqualTo("Select a delivery date."));
    }
}

internal sealed class TestDataEncryptor : IDataEncryptor
{
    public string? Protect(string? plaintext, string purpose) => plaintext;

    public string? Unprotect(string? storedValue, string purpose) => storedValue;

    public string CreateLookup(string normalizedValue, string purpose) => normalizedValue;

    public IReadOnlyCollection<string> CreateLookupCandidates(string normalizedValue, string purpose) =>
        [normalizedValue];
}
