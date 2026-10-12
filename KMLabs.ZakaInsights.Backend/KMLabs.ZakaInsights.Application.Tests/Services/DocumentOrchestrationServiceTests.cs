using KMLabs.Notifications.Options;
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
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute;

namespace KMLabs.ZakaInsights.Application.Tests.Services;

public sealed class DocumentRetentionServiceTests
{
    private IUserSettingsService _settings = null!;
    private IBenefitsService _benefits = null!;
    private IDocumentService _documents = null!;
    private DocumentRetentionService _service = null!;

    [SetUp]
    public void SetUp()
    {
        _settings = Substitute.For<IUserSettingsService>();
        _settings.GetDocumentPasswordStatusAsync(Arg.Any<CancellationToken>())
            .Returns(new DocumentPasswordStatus(false));
        _benefits = Substitute.For<IBenefitsService>();
        _documents = Substitute.For<IDocumentService>();
        _service = new DocumentRetentionService(
            Substitute.For<ICapitecBankService>(),
            Substitute.For<IDiscoveryBankService>(),
            Substitute.For<ISalaryService>(),
            _benefits,
            _documents,
            _settings,
            null!,
            null!,
            null!,
            Substitute.For<ICurrentUserContext>());
    }

    [Test]
    public void ImportCapitecStatementAsync_WithoutPassword_ThrowsBeforeImport()
    {
        AssertPasswordRequired(
            stream => _service.ImportCapitecStatementAsync(
                stream,
                "statement.pdf",
                "application/pdf"));
    }

    [Test]
    public void ImportDiscoveryStatementAsync_WithoutPassword_ThrowsBeforeImport()
    {
        AssertPasswordRequired(
            stream => _service.ImportDiscoveryStatementAsync(
                stream,
                "statement.pdf",
                "application/pdf"));
    }

    [Test]
    public void ImportDiscoveryTransactionsAsync_WithoutPassword_ThrowsBeforeImport()
    {
        AssertPasswordRequired(
            stream => _service.ImportDiscoveryTransactionsAsync(
                stream,
                "transactions.csv",
                "text/csv"));
    }

    [Test]
    public void ImportPaySlipAsync_WithoutPassword_ThrowsBeforeImport()
    {
        AssertPasswordRequired(
            stream => _service.ImportPaySlipAsync(
                stream,
                "Sage",
                "payslip.pdf",
                "application/pdf"));
    }

    [Test]
    public void ImportBenefitAsync_WithoutPassword_ThrowsBeforeImport()
    {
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

public sealed class BudgetDocumentEmailSenderTests
{
    [Test]
    public void SendAsync_WithInvalidRecipientAddress_ThrowsBeforeSmtpConnection()
    {
        var options = new EmailOptions
        {
            FromAddress = "reports@example.com",
            FromName = "Zaka Insights",
            Smtp = new SmtpEmailOptions
            {
                Host = "localhost",
                Port = 25,
                Username = string.Empty,
                Password = string.Empty
            }
        };
        var service = new BudgetDocumentEmailSender(
            Microsoft.Extensions.Options.Options.Create(options),
            NullLogger<BudgetDocumentEmailSender>.Instance);

        Assert.ThrowsAsync<FormatException>(
            () => service.SendAsync(
                "not-an-email",
                "Customer",
                "Subject",
                "<p>Body</p>",
                Array.Empty<GeneratedDocument>()));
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
