using AutoMapper;
using KMLabs.ZakaInsights.Application.Mapping;
using KMLabs.ZakaInsights.Application.Providers;
using KMLabs.ZakaInsights.Application.Security;
using KMLabs.ZakaInsights.Application.Services;
using KMLabs.ZakaInsights.DataAccess.Benefits.PetrolCard.StandardBank.Context;
using KMLabs.ZakaInsights.DataAccess.Benefits.PetrolCard.StandardBank.Entities;
using KMLabs.ZakaInsights.DocumentsImporter.Benefits.Core.Enums;
using KMLabs.ZakaInsights.DocumentsImporter.Benefits.Interfaces;
using KMLabs.ZakaInsights.DocumentsImporter.Benefits.PetrolCard.Providers.StandardBank.Enums;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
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
        var mapperConfiguration = new MapperConfiguration(
            configuration => configuration.AddProfile<BenefitsMappingProfile>(),
            NullLoggerFactory.Instance);
        var providerAdapter = new StandardBankPetrolCardProviderAdapter(
            currentUser,
            _db,
            mapperConfiguration.CreateMapper());
        _service = new BenefitsService(
            _importer,
            currentUser,
            [providerAdapter]);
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

    [Test]
    public async Task GetPetrolCardsAsync_WithImportedData_ReturnsCompleteProviderDataInStatementOrder()
    {
        var september = CreateStatement("user-17");
        september.TotalAmount = 1_251.98m;
        september.DocumentId = 73;
        september.Vehicle = new StandardBankPetrolCardVehicle
        {
            VehicleDescription = "2026 VW POLO 1.0 TSI",
            RegistrationNumber = "NF45SLGP",
            OpeningOdometer = 8,
            ClosingOdometer = 1_022,
            DistanceTravelledKilometres = 1_014,
            TankCapacityLitres = 40m,
            FuelType = "Petrol"
        };
        september.Usage = new StandardBankPetrolCardUsage
        {
            KilometresCovered = 1_014,
            LitresFuelled = 45m,
            AverageLitresPer100Kilometres = 4.44m,
            AverageKilometresPerLitre = 22.53m
        };
        september.Transactions.Add(new StandardBankPetrolCardTransaction
        {
            TransactionDate = new DateTime(2026, 9, 30, 0, 0, 0, DateTimeKind.Utc),
            Description = "Admin Fee",
            TotalAmount = 21.03m,
            VatInclusiveAmount = 2.74m
        });
        september.Transactions.Add(new StandardBankPetrolCardTransaction
        {
            TransactionDate = new DateTime(2026, 9, 3, 0, 0, 0, DateTimeKind.Utc),
            TransactionTime = new TimeSpan(16, 54, 0),
            Description = "FUEL",
            Merchant = "HILLSIDE MOTORS",
            Town = "JOHANNESBU",
            OilCompany = "SHELL",
            Odometer = 8,
            DistanceKilometres = 0,
            Litres = 7.40m,
            TotalAmount = 200m,
            InterestAmount = .58m,
            CostPerLitre = 27.03m,
            LitresPer100Kilometres = 1.55m,
            KilometresPerLitre = 64.59m
        });
        var august = CreateStatement("user-17");
        august.StatementMonth = new DateTime(2026, 8, 1, 0, 0, 0, DateTimeKind.Utc);
        august.PetrolCard = september.PetrolCard;
        september.PetrolCard.CompanyLimit = 1_000m;
        var anotherUsersStatement = CreateStatement("another-user");
        _db.Statements.AddRange(august, september, anotherUsersStatement);
        await _db.SaveChangesAsync();

        var result = await _service.GetPetrolCardsAsync();

        var card = result.Single();
        var statement = card.Statements.First();
        Assert.Multiple(() =>
        {
            Assert.That(card.Provider, Is.EqualTo("Standard Bank"));
            Assert.That(card.CompanyLimit, Is.EqualTo(1_000m));
            Assert.That(card.Statements.Select(item => item.StatementMonth.Month), Is.EqualTo(new[] { 9, 8 }));
            Assert.That(statement.TotalAmount, Is.EqualTo(1_251.98m));
            Assert.That(statement.DocumentId, Is.EqualTo(73));
            Assert.That(statement.Vehicle.VehicleDescription, Is.EqualTo("2026 VW POLO 1.0 TSI"));
            Assert.That(statement.Vehicle.RegistrationNumber, Is.EqualTo("NF45SLGP"));
            Assert.That(statement.Vehicle.OpeningOdometer, Is.EqualTo(8));
            Assert.That(statement.Vehicle.ClosingOdometer, Is.EqualTo(1_022));
            Assert.That(statement.Vehicle.DistanceTravelledKilometres, Is.EqualTo(1_014));
            Assert.That(statement.Vehicle.TankCapacityLitres, Is.EqualTo(40m));
            Assert.That(statement.Vehicle.FuelType, Is.EqualTo("Petrol"));
            Assert.That(statement.Usage.KilometresCovered, Is.EqualTo(1_014));
            Assert.That(statement.Usage.LitresFuelled, Is.EqualTo(45m));
            Assert.That(statement.Usage.AverageLitresPer100Kilometres, Is.EqualTo(4.44m));
            Assert.That(statement.Usage.AverageKilometresPerLitre, Is.EqualTo(22.53m));
            Assert.That(statement.Transactions.Count, Is.EqualTo(2));
        });
        var fuel = statement.Transactions.Single(item => item.Description == "FUEL");
        Assert.Multiple(() =>
        {
            Assert.That(fuel.TransactionTime, Is.EqualTo(new TimeSpan(16, 54, 0)));
            Assert.That(fuel.Merchant, Is.EqualTo("HILLSIDE MOTORS"));
            Assert.That(fuel.Town, Is.EqualTo("JOHANNESBU"));
            Assert.That(fuel.OilCompany, Is.EqualTo("SHELL"));
            Assert.That(fuel.Odometer, Is.EqualTo(8));
            Assert.That(fuel.DistanceKilometres, Is.Zero);
            Assert.That(fuel.Litres, Is.EqualTo(7.40m));
            Assert.That(fuel.TotalAmount, Is.EqualTo(200m));
            Assert.That(fuel.InterestAmount, Is.EqualTo(.58m));
            Assert.That(fuel.CostPerLitre, Is.EqualTo(27.03m));
            Assert.That(fuel.LitresPer100Kilometres, Is.EqualTo(1.55m));
            Assert.That(fuel.KilometresPerLitre, Is.EqualTo(64.59m));
        });
        var fee = statement.Transactions.Single(item => item.Description == "Admin Fee");
        Assert.Multiple(() =>
        {
            Assert.That(fee.TransactionTime, Is.Null);
            Assert.That(fee.VatInclusiveAmount, Is.EqualTo(2.74m));
            Assert.That(fee.TotalAmount, Is.EqualTo(21.03m));
        });
    }

    [Test]
    public async Task UpdatePetrolCardLimitAsync_WithOwnedCard_PersistsLimitAndTimestamp()
    {
        var statement = CreateStatement("user-17");
        var originalUpdatedAt = statement.PetrolCard.UpdatedAtUtc;
        _db.Statements.Add(statement);
        await _db.SaveChangesAsync();

        await _service.UpdatePetrolCardLimitAsync("Standard Bank", statement.PetrolCard.Id, 1_500m);

        _db.ChangeTracker.Clear();
        var card = await _db.PetrolCards.SingleAsync(item => item.Id == statement.PetrolCard.Id);
        Assert.Multiple(() =>
        {
            Assert.That(card.CompanyLimit, Is.EqualTo(1_500m));
            Assert.That(card.UpdatedAtUtc, Is.GreaterThanOrEqualTo(originalUpdatedAt));
        });
    }

    [Test]
    public void UpdatePetrolCardLimitAsync_WithNegativeLimit_RejectsWithoutPersistence()
    {
        var statement = CreateStatement("user-17");
        statement.PetrolCard.CompanyLimit = 1_000m;
        _db.Statements.Add(statement);
        _db.SaveChanges();

        var exception = Assert.ThrowsAsync<InvalidOperationException>(() =>
            _service.UpdatePetrolCardLimitAsync("Standard Bank", statement.PetrolCard.Id, -1m));

        Assert.That(exception!.Message, Is.EqualTo("Company limit cannot be negative."));
        Assert.That(statement.PetrolCard.CompanyLimit, Is.EqualTo(1_000m));
    }

    [Test]
    public void UpdatePetrolCardLimitAsync_WithAnotherUsersCard_ReturnsNotFoundWithoutPersistence()
    {
        var statement = CreateStatement("another-user");
        _db.Statements.Add(statement);
        _db.SaveChanges();

        var exception = Assert.ThrowsAsync<KeyNotFoundException>(() =>
            _service.UpdatePetrolCardLimitAsync("Standard Bank", statement.PetrolCard.Id, 1_500m));

        Assert.That(exception!.Message, Is.EqualTo("The petrol card could not be found."));
        Assert.That(statement.PetrolCard.CompanyLimit, Is.Zero);
    }

    [Test]
    public void UpdatePetrolCardLimitAsync_WithUnregisteredProvider_RejectsWithoutUpdatingAnotherProvider()
    {
        var statement = CreateStatement("user-17");
        statement.PetrolCard.CompanyLimit = 1_000m;
        _db.Statements.Add(statement);
        _db.SaveChanges();

        var exception = Assert.ThrowsAsync<InvalidOperationException>(() =>
            _service.UpdatePetrolCardLimitAsync("Investec", statement.PetrolCard.Id, 1_500m));

        Assert.That(exception!.Message, Is.EqualTo("Benefit provider is not supported."));
        Assert.That(statement.PetrolCard.CompanyLimit, Is.EqualTo(1_000m));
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
