using AutoMapper;
using KMLabs.ZakaInsights.Application.Mapping;
using KMLabs.ZakaInsights.Application.Providers;
using KMLabs.ZakaInsights.Application.Security;
using KMLabs.ZakaInsights.Application.Services;
using KMLabs.ZakaInsights.DataAccess.Transfers.Context;
using KMLabs.ZakaInsights.DataAccess.Transfers.Entities;
using KMLabs.ZakaInsights.DataAccess.Transfers.Seeding;
using KMLabs.ZakaInsights.Domain.Financial;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace KMLabs.ZakaInsights.Application.Tests.Services;

public sealed class TransferRuleServiceTests
{
    private SqliteConnection _connection = null!;
    private TransfersDbContext _db = null!;
    private TransferRuleService _service = null!;

    [SetUp]
    public async Task SetUp()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        await _connection.OpenAsync();
        _db = new TransfersDbContext(
            new DbContextOptionsBuilder<TransfersDbContext>()
                .UseSqlite(_connection)
                .UseSeeding(SystemTransferRuleSeeder.Seed)
                .UseAsyncSeeding(SystemTransferRuleSeeder.SeedAsync)
                .Options,
            new TestDataEncryptor());
        await _db.Database.EnsureCreatedAsync();

        var currentUser = Substitute.For<ICurrentUserContext>();
        currentUser.UserId.Returns("user-17");
        var mapperConfiguration = new MapperConfiguration(
            configuration => configuration.AddProfile<FinancialMappingProfile>(),
            NullLoggerFactory.Instance);
        _service = new TransferRuleService(
            _db,
            currentUser,
            mapperConfiguration.CreateMapper(),
            Array.Empty<IFinancialProviderAdapter>());
    }

    [TearDown]
    public async Task TearDown()
    {
        await _db.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [Test]
    public async Task GetSystemAsync_ReturnsPersistedRulesWithTypeSpecificEnabledState()
    {
        var rules = await _service.GetSystemAsync(true, false);

        Assert.Multiple(() =>
        {
            Assert.That(rules, Has.Count.EqualTo(6));
            Assert.That(
                rules.Where(rule => rule.Type == TransferRuleType.InterAccount),
                Has.All.Property("IsEnabled").True);
            Assert.That(
                rules.Where(rule => rule.Type == TransferRuleType.CrossBank),
                Has.All.Property("IsEnabled").False);
        });

        var overduePayment = rules.Single(rule =>
            rule.Key == "discovery-credit-card-overdue-payment");
        Assert.Multiple(() =>
        {
            Assert.That(overduePayment.Provider, Is.EqualTo("Discovery"));
            Assert.That(overduePayment.SourcePattern, Does.Contain("available balance"));
            Assert.That(overduePayment.DestinationPattern, Does.Contain("overdue amount"));
            Assert.That(overduePayment.MatchRequirements, Does.Contain("destination account suffix"));
        });
    }

    [Test]
    public async Task SeedAsync_WhenCatalogHasDrifted_RestoresApplicationManagedRules()
    {
        var overduePayment = await _db.SystemTransferRules.SingleAsync(rule =>
            rule.Key == "discovery-credit-card-overdue-payment");
        overduePayment.Name = "Stale name";
        _db.SystemTransferRules.Add(new SystemTransferRule
        {
            Key = "obsolete-rule",
            Name = "Obsolete",
            Provider = "Unknown",
            Type = TransferRuleType.InterAccount,
            SourcePattern = "Source",
            DestinationPattern = "Destination",
            MatchRequirements = "Requirements"
        });
        await _db.SaveChangesAsync();

        await SystemTransferRuleSeeder.SeedAsync(_db, false, CancellationToken.None);

        var rules = await _db.SystemTransferRules
            .AsNoTracking()
            .ToListAsync();
        Assert.Multiple(() =>
        {
            Assert.That(rules, Has.Count.EqualTo(6));
            Assert.That(rules, Has.None.Property("Key").EqualTo("obsolete-rule"));
            Assert.That(
                rules.Single(rule => rule.Key == "discovery-credit-card-overdue-payment").Name,
                Is.EqualTo("Credit-card overdue payment"));
        });
    }
}
