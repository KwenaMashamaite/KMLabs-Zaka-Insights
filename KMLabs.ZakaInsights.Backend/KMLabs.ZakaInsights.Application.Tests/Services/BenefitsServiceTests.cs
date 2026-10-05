using KMLabs.ZakaInsights.Application.Security;
using KMLabs.ZakaInsights.Application.Services;
using KMLabs.ZakaInsights.DataAccess.Benefits.PetrolCard.StandardBank.Context;
using KMLabs.ZakaInsights.DataAccess.Benefits.PetrolCard.StandardBank.Entities;
using KMLabs.ZakaInsights.DocumentsImporter.Benefits.Core.Enums;
using KMLabs.ZakaInsights.DocumentsImporter.Benefits.Interfaces;
using KMLabs.ZakaInsights.DocumentsImporter.Benefits.PetrolCard.Providers.StandardBank.Enums;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using NSubstitute;

namespace KMLabs.ZakaInsights.Application.Tests.Services;

public sealed class BenefitsServiceTests
{
    private SqliteConnection _connection = null!;
    private StandardBankPetrolCardDbContext _db = null!;
    private IBenefitImportService _importer = null!;
    private BenefitsService _service = null!;

    [SetUp]
    public async Task SetUp()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        await _connection.OpenAsync();
        _db = new StandardBankPetrolCardDbContext(
            new DbContextOptionsBuilder<StandardBankPetrolCardDbContext>()
                .UseSqlite(_connection)
                .Options,
            new TestDataEncryptor());
        await _db.Database.EnsureCreatedAsync();

        _importer = Substitute.For<IBenefitImportService>();
        var currentUser = Substitute.For<ICurrentUserContext>();
        currentUser.UserId.Returns("user-17");
        _service = new BenefitsService(_importer, currentUser, _db);
    }

    [TearDown]
    public async Task TearDown()
    {
        await _db.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [Test]
    public async Task ImportAsync_WithPetrolCardStandardBank_RoutesCompleteRequestAndReturnsStatementMetadata()
    {
        var statement = CreateStatement("user-17");
        _db.Statements.Add(statement);
        await _db.SaveChangesAsync();
        using var content = new MemoryStream([1, 2, 3]);
        _importer.ImportAsync(
                BenefitType.PetrolCard,
                BenefitProvider.StandardBank,
                StandardBankPetrolCardImportType.Pdf,
                content,
                "user-17",
                Arg.Any<CancellationToken>())
            .Returns(statement.Id);

        var result = await _service.ImportAsync(
            content,
            "PetrolCard",
            "StandardBank");

        Assert.Multiple(() =>
        {
            Assert.That(result.StatementId, Is.EqualTo(statement.Id));
            Assert.That(result.StatementMonth, Is.EqualTo(new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc)));
        });
        await _importer.Received(1).ImportAsync(
            BenefitType.PetrolCard,
            BenefitProvider.StandardBank,
            StandardBankPetrolCardImportType.Pdf,
            content,
            "user-17",
            Arg.Any<CancellationToken>());
    }

    [Test]
    public void ImportAsync_WithUnsupportedBenefit_RejectsBeforeImporterCall()
    {
        using var content = new MemoryStream([1]);

        var exception = Assert.ThrowsAsync<InvalidOperationException>(() =>
            _service.ImportAsync(content, "MedicalAid", "StandardBank"));

        Assert.That(exception!.Message, Is.EqualTo("Benefit type is not supported."));
        _ = _importer.DidNotReceiveWithAnyArgs()
            .ImportAsync(default, default, default!, default!, default!, default);
    }

    [Test]
    public async Task LinkDocumentAsync_WithOwnedStatement_PersistsDocumentReference()
    {
        var statement = CreateStatement("user-17");
        _db.Statements.Add(statement);
        await _db.SaveChangesAsync();

        await _service.LinkDocumentAsync(
            "PetrolCard",
            "StandardBank",
            statement.Id,
            73);

        _db.ChangeTracker.Clear();
        var persisted = await _db.Statements.SingleAsync(item => item.Id == statement.Id);
        Assert.That(persisted.DocumentId, Is.EqualTo(73));
    }

    [Test]
    public void LinkDocumentAsync_WithAnotherUsersStatement_DoesNotUpdateStatement()
    {
        var statement = CreateStatement("another-user");
        _db.Statements.Add(statement);
        _db.SaveChanges();

        Assert.ThrowsAsync<InvalidOperationException>(() =>
            _service.LinkDocumentAsync(
                "PetrolCard",
                "StandardBank",
                statement.Id,
                73));
        Assert.That(statement.DocumentId, Is.Null);
    }

    private static StandardBankPetrolCardStatement CreateStatement(string userId)
    {
        return new StandardBankPetrolCardStatement
        {
            PetrolCard = new StandardBankPetrolCard
            {
                UserId = userId,
                CreatedAtUtc = DateTime.UtcNow,
                UpdatedAtUtc = DateTime.UtcNow
            },
            StatementMonth = new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc),
            CompanyName = "ENTELECT SOFTWARE PTY LTD",
            UploadedAtUtc = DateTime.UtcNow,
            Vehicle = new StandardBankPetrolCardVehicle(),
            Usage = new StandardBankPetrolCardUsage()
        };
    }
}
