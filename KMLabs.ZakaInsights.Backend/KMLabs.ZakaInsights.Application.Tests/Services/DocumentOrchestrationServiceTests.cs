using KMLabs.Notifications.Options;
using KMLabs.ZakaInsights.Application.Exceptions;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Models;
using KMLabs.ZakaInsights.Application.Security;
using KMLabs.ZakaInsights.Application.Services;
using KMLabs.ZakaInsights.DataAccess.Auth.Context;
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
    private DocumentRetentionService _service = null!;

    [SetUp]
    public void SetUp()
    {
        _settings = Substitute.For<IUserSettingsService>();
        _settings.GetDocumentPasswordStatusAsync(Arg.Any<CancellationToken>())
            .Returns(new DocumentPasswordStatus(false));
        _service = new DocumentRetentionService(
            Substitute.For<ICapitecBankService>(),
            Substitute.For<IDiscoveryBankService>(),
            Substitute.For<ISalaryService>(),
            Substitute.For<IDocumentService>(),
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

    private static void AssertPasswordRequired(Func<Stream, Task> action)
    {
        using var stream = new MemoryStream([1]);

        Assert.ThrowsAsync<DocumentPasswordRequiredException>(() => action(stream));
    }
}

public sealed class BudgetDocumentDeliverySettingsServiceTests
{
    private SqliteConnection _connection = null!;
    private AuthDbContext _db = null!;
    private IFeatureAvailabilityService _features = null!;
    private BudgetDocumentDeliveryDefaults _defaults = null!;
    private BudgetDocumentDeliverySettingsService _service = null!;

    [SetUp]
    public async Task SetUp()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        await _connection.OpenAsync();
        _db = new AuthDbContext(
            new DbContextOptionsBuilder<AuthDbContext>()
                .UseSqlite(_connection)
                .Options,
            new TestDataEncryptor());
        await _db.Database.EnsureCreatedAsync();

        var currentUser = Substitute.For<ICurrentUserContext>();
        currentUser.UserId.Returns("current-user");
        _features = Substitute.For<IFeatureAvailabilityService>();
        _defaults = new BudgetDocumentDeliveryDefaults(
            5,
            new TimeOnly(8, 30),
            TimeZoneInfo.Utc);
        _service = new BudgetDocumentDeliverySettingsService(
            _db,
            Substitute.For<IBudgetService>(),
            currentUser,
            _defaults,
            _features);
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
            Assert.That(result.ReportSelection, Is.EqualTo(BudgetDocumentDeliveryReportSelection.Standard));
        });
    }

    [Test]
    public void UpdateAsync_WithInvalidReportSelection_Throws()
    {
        var request = new UpdateBudgetDocumentDeliverySettings(
            true,
            null,
            null,
            (BudgetDocumentDeliveryReportSelection)999);

        var exception = Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.UpdateAsync(request));

        Assert.That(exception!.Message, Is.EqualTo("Select a valid budget report type."));
    }

    [Test]
    public void UpdateAsync_WithUnavailableAdvancedReport_Throws()
    {
        _features.IsEnabledAsync(
                FeatureNames.AdvancedBudgetReports,
                Arg.Any<CancellationToken>())
            .Returns(false);
        var request = new UpdateBudgetDocumentDeliverySettings(
            true,
            null,
            null,
            BudgetDocumentDeliveryReportSelection.Advanced);

        var exception = Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.UpdateAsync(request));

        Assert.That(
            exception!.Message,
            Is.EqualTo("Advanced budget reports are not currently available."));
    }

    [Test]
    public void UpdateAsync_WithCustomScheduleMissingDate_Throws()
    {
        var request = new UpdateBudgetDocumentDeliverySettings(
            false,
            null,
            new TimeOnly(8, 0),
            BudgetDocumentDeliveryReportSelection.Standard);

        var exception = Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.UpdateAsync(request));

        Assert.That(exception!.Message, Is.EqualTo("Select a delivery date."));
    }
}

public sealed class BudgetDocumentDeliveryServiceTests
{
    [Test]
    public void DeliverAsync_WithInvalidReportSelection_Throws()
    {
        var service = CreateService(out _);

        var exception = Assert.ThrowsAsync<InvalidOperationException>(
            () => service.DeliverAsync(
                "document",
                (BudgetDocumentDeliveryReportSelection)999));

        Assert.That(exception!.Message, Is.EqualTo("Select a valid budget report type."));
    }

    [Test]
    public void DeliverAsync_WithUnavailableAdvancedReport_Throws()
    {
        var service = CreateService(out var features);
        features.IsEnabledAsync(
                FeatureNames.AdvancedBudgetReports,
                Arg.Any<CancellationToken>())
            .Returns(false);

        var exception = Assert.ThrowsAsync<InvalidOperationException>(
            () => service.DeliverAsync(
                "document",
                BudgetDocumentDeliveryReportSelection.Advanced));

        Assert.That(
            exception!.Message,
            Is.EqualTo("Advanced budget reports are not currently available."));
    }

    private static BudgetDocumentDeliveryService CreateService(
        out IFeatureAvailabilityService features)
    {
        features = Substitute.For<IFeatureAvailabilityService>();
        return new BudgetDocumentDeliveryService(
            null!,
            Substitute.For<IUserExecutionContext>(),
            Substitute.For<ICurrentUserContext>(),
            Substitute.For<IDocumentGenerationService>(),
            Substitute.For<IBudgetService>(),
            new BudgetDocumentDeliveryDefaults(5, new TimeOnly(8, 0), TimeZoneInfo.Utc),
            Substitute.For<IBudgetDocumentEmailSender>(),
            Substitute.For<IRazorComponentRenderer>(),
            NullLogger<BudgetDocumentDeliveryService>.Instance,
            features);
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
