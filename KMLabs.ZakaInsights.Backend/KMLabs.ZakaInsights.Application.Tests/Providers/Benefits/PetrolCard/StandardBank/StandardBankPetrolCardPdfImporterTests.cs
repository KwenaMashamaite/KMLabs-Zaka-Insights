using AutoMapper;
using KMLabs.ZakaInsights.DataAccess.Benefits.PetrolCard.StandardBank.Context;
using KMLabs.ZakaInsights.DataAccess.Interfaces;
using KMLabs.ZakaInsights.DocumentsImporter.Benefits.Core.Exceptions;
using KMLabs.ZakaInsights.DocumentsImporter.Benefits.PetrolCard.Providers.StandardBank.Importers;
using KMLabs.ZakaInsights.DocumentsImporter.Benefits.PetrolCard.Providers.StandardBank.Mapping;
using KMLabs.ZakaInsights.DocumentsImporter.Benefits.PetrolCard.Providers.StandardBank.Models;
using KMLabs.ZakaInsights.DocumentsImporter.Benefits.PetrolCard.Providers.StandardBank.Parser;
using KMLabs.ZakaInsights.DocumentsImporter.Benefits.PetrolCard.Providers.StandardBank.Reader;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace KMLabs.ZakaInsights.Application.Tests.Providers.Benefits.PetrolCard.StandardBank;

public sealed class StandardBankPetrolCardPdfImporterTests
{
    private const string UserId = "user-1";

    private SqliteConnection _connection = null!;
    private StandardBankPetrolCardDbContext _db = null!;
    private IStandardBankPetrolCardPdfReader _reader = null!;
    private IStandardBankPetrolCardPdfParser _parser = null!;
    private StandardBankPetrolCardPdfImporter _importer = null!;

    [SetUp]
    public async Task SetUp()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        await _connection.OpenAsync();

        var options = new DbContextOptionsBuilder<StandardBankPetrolCardDbContext>()
            .UseSqlite(_connection)
            .Options;
        _db = new StandardBankPetrolCardDbContext(options, new PlaintextDataEncryptor());
        await _db.Database.EnsureCreatedAsync();

        _reader = Substitute.For<IStandardBankPetrolCardPdfReader>();
        _parser = Substitute.For<IStandardBankPetrolCardPdfParser>();
        _reader.Read(Arg.Any<Stream>()).Returns(new StandardBankPetrolCardPdfExtract());

        var mapperConfiguration = new MapperConfiguration(
            configuration => configuration.AddProfile<StandardBankPetrolCardMappingProfile>(),
            NullLoggerFactory.Instance);
        mapperConfiguration.AssertConfigurationIsValid();

        _importer = new StandardBankPetrolCardPdfImporter(
            _db,
            _reader,
            _parser,
            mapperConfiguration.CreateMapper());
    }

    [TearDown]
    public async Task TearDown()
    {
        await _db.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [Test]
    public async Task ImportAsync_NewStatement_PersistsCompleteProviderData()
    {
        _parser.Parse(Arg.Any<StandardBankPetrolCardPdfExtract>()).Returns(CreateImport());

        var statementId = await _importer.ImportAsync(new MemoryStream([1, 2, 3]), UserId);

        _db.ChangeTracker.Clear();
        var card = await _db.PetrolCards
            .Include(item => item.Statements)
            .ThenInclude(item => item.Vehicle)
            .Include(item => item.Statements)
            .ThenInclude(item => item.Usage)
            .Include(item => item.Statements)
            .ThenInclude(item => item.Transactions)
            .SingleAsync();
        var statement = card.Statements.Single();
        var fuel = statement.Transactions.Single(item => item.Description == "FUEL");
        var fee = statement.Transactions.Single(item => item.Description == "Admin Fee");

        Assert.Multiple(() =>
        {
            Assert.That(statementId, Is.EqualTo(statement.Id));
            Assert.That(card.UserId, Is.EqualTo(UserId));
            Assert.That(card.CompanyLimit, Is.Zero);
            Assert.That(card.CreatedAtUtc, Is.Not.EqualTo(default(DateTime)));
            Assert.That(card.UpdatedAtUtc, Is.Not.EqualTo(default(DateTime)));
            Assert.That(statement.StatementMonth, Is.EqualTo(new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc)));
            Assert.That(statement.CompanyName, Is.EqualTo("ENTELECT SOFTWARE PTY LTD"));
            Assert.That(statement.TotalAmount, Is.EqualTo(221.03m));
            Assert.That(statement.DocumentId, Is.Null);
            Assert.That(statement.Vehicle.VehicleDescription, Is.EqualTo("2026 VW POLO 1.0 TSI"));
            Assert.That(statement.Vehicle.RegistrationNumber, Is.EqualTo("NF45SLGP"));
            Assert.That(statement.Vehicle.OpeningOdometer, Is.EqualTo(8));
            Assert.That(statement.Vehicle.ClosingOdometer, Is.EqualTo(1022));
            Assert.That(statement.Vehicle.DistanceTravelledKilometres, Is.EqualTo(1014));
            Assert.That(statement.Vehicle.TankCapacityLitres, Is.EqualTo(40m));
            Assert.That(statement.Vehicle.FuelType, Is.EqualTo("Petrol"));
            Assert.That(statement.Usage.KilometresCovered, Is.EqualTo(1014));
            Assert.That(statement.Usage.LitresFuelled, Is.EqualTo(7.40m));
            Assert.That(statement.Usage.AverageLitresPer100Kilometres, Is.EqualTo(1.55m));
            Assert.That(statement.Usage.AverageKilometresPerLitre, Is.EqualTo(64.59m));
            Assert.That(statement.Transactions, Has.Count.EqualTo(2));
            Assert.That(fuel.TransactionTime, Is.EqualTo(new TimeSpan(16, 54, 0)));
            Assert.That(fuel.Merchant, Is.EqualTo("OXFORD FILL ST"));
            Assert.That(fuel.Town, Is.EqualTo("JOHANNESBU"));
            Assert.That(fuel.OilCompany, Is.EqualTo("ENGEN"));
            Assert.That(fuel.Odometer, Is.EqualTo(486));
            Assert.That(fuel.DistanceKilometres, Is.EqualTo(478));
            Assert.That(fuel.Litres, Is.EqualTo(7.40m));
            Assert.That(fuel.TotalAmount, Is.EqualTo(200m));
            Assert.That(fuel.InterestAmount, Is.EqualTo(0.58m));
            Assert.That(fuel.CostPerLitre, Is.EqualTo(27.03m));
            Assert.That(fuel.LitresPer100Kilometres, Is.EqualTo(1.55m));
            Assert.That(fuel.KilometresPerLitre, Is.EqualTo(64.59m));
            Assert.That(fee.TransactionTime, Is.Null);
            Assert.That(fee.TotalAmount, Is.EqualTo(21.03m));
            Assert.That(fee.VatInclusiveAmount, Is.EqualTo(2.74m));
        });
    }

    [Test]
    public async Task ImportAsync_ExistingMonth_ReplacesProviderDataAndPreservesLimitAndDocument()
    {
        _parser.Parse(Arg.Any<StandardBankPetrolCardPdfExtract>())
            .Returns(CreateImport(), CreateReplacementImport());

        var originalStatementId = await _importer.ImportAsync(new MemoryStream([1]), UserId);
        var card = await _db.PetrolCards.SingleAsync();
        var statement = await _db.Statements.SingleAsync();
        card.CompanyLimit = 2500m;
        statement.DocumentId = 42;
        await _db.SaveChangesAsync();

        var replacementStatementId = await _importer.ImportAsync(new MemoryStream([2]), UserId);

        _db.ChangeTracker.Clear();
        var persistedCard = await _db.PetrolCards.SingleAsync();
        var persistedStatement = await _db.Statements
            .Include(item => item.Vehicle)
            .Include(item => item.Usage)
            .Include(item => item.Transactions)
            .SingleAsync();

        Assert.Multiple(() =>
        {
            Assert.That(replacementStatementId, Is.EqualTo(originalStatementId));
            Assert.That(persistedCard.CompanyLimit, Is.EqualTo(2500m));
            Assert.That(persistedStatement.DocumentId, Is.EqualTo(42));
            Assert.That(persistedStatement.CompanyName, Is.EqualTo("UPDATED COMPANY"));
            Assert.That(persistedStatement.TotalAmount, Is.EqualTo(50m));
            Assert.That(persistedStatement.Vehicle.RegistrationNumber, Is.EqualTo("UPDATED"));
            Assert.That(persistedStatement.Usage.LitresFuelled, Is.EqualTo(2m));
            Assert.That(persistedStatement.Transactions, Has.Count.EqualTo(1));
            Assert.That(persistedStatement.Transactions.Single().Description, Is.EqualTo("Replacement charge"));
        });
    }

    [Test]
    public void ImportAsync_CancelledToken_PropagatesCancellationWithoutPersistence()
    {
        _parser.Parse(Arg.Any<StandardBankPetrolCardPdfExtract>()).Returns(CreateImport());
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        Assert.ThrowsAsync<OperationCanceledException>(
            () => _importer.ImportAsync(new MemoryStream([1]), UserId, cancellation.Token));

        Assert.Multiple(() =>
        {
            Assert.That(_db.PetrolCards.Count(), Is.Zero);
            Assert.That(_db.Statements.Count(), Is.Zero);
            Assert.That(_db.Transactions.Count(), Is.Zero);
        });
    }

    [Test]
    public void ImportAsync_UnreadablePdf_ThrowsBenefitValidationExceptionWithoutPersistence()
    {
        _reader
            .When(reader => reader.Read(Arg.Any<Stream>()))
            .Do(_ => throw new InvalidOperationException("Damaged PDF"));

        var exception = Assert.ThrowsAsync<BenefitImportValidationException>(
            () => _importer.ImportAsync(new MemoryStream([1]), UserId));

        Assert.Multiple(() =>
        {
            Assert.That(
                exception!.Message,
                Is.EqualTo(
                    "The uploaded file could not be read as a valid Standard Bank petrol-card PDF statement. Damaged PDF"));
            Assert.That(_db.PetrolCards.Count(), Is.Zero);
            Assert.That(_db.Statements.Count(), Is.Zero);
            Assert.That(_db.Transactions.Count(), Is.Zero);
        });
    }

    [Test]
    public void ImportAsync_ParserRejectsDocument_PreservesProviderValidationFailure()
    {
        var validationFailure = new BenefitImportValidationException("Official document validation failed.");
        _parser
            .When(parser => parser.Parse(Arg.Any<StandardBankPetrolCardPdfExtract>()))
            .Do(_ => throw validationFailure);

        var exception = Assert.ThrowsAsync<BenefitImportValidationException>(
            () => _importer.ImportAsync(new MemoryStream([1]), UserId));

        Assert.Multiple(() =>
        {
            Assert.That(exception, Is.SameAs(validationFailure));
            Assert.That(_db.PetrolCards.Count(), Is.Zero);
            Assert.That(_db.Statements.Count(), Is.Zero);
        });
    }

    private static StandardBankPetrolCardImport CreateImport()
    {
        return new StandardBankPetrolCardImport
        {
            StatementMonth = new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc),
            CompanyName = "ENTELECT SOFTWARE PTY LTD",
            TotalAmount = 221.03m,
            Vehicle = new StandardBankPetrolCardVehicleImport
            {
                VehicleDescription = "2026 VW POLO 1.0 TSI",
                RegistrationNumber = "NF45SLGP",
                OpeningOdometer = 8,
                ClosingOdometer = 1022,
                DistanceTravelledKilometres = 1014,
                TankCapacityLitres = 40m,
                FuelType = "Petrol"
            },
            Usage = new StandardBankPetrolCardUsageImport
            {
                KilometresCovered = 1014,
                LitresFuelled = 7.40m,
                AverageLitresPer100Kilometres = 1.55m,
                AverageKilometresPerLitre = 64.59m
            },
            Transactions =
            [
                new StandardBankPetrolCardTransactionImport
                {
                    TransactionDate = new DateTime(2026, 9, 21, 0, 0, 0, DateTimeKind.Utc),
                    TransactionTime = new TimeSpan(16, 54, 0),
                    Description = "FUEL",
                    Merchant = "OXFORD FILL ST",
                    Town = "JOHANNESBU",
                    OilCompany = "ENGEN",
                    Odometer = 486,
                    DistanceKilometres = 478,
                    Litres = 7.40m,
                    TotalAmount = 200m,
                    InterestAmount = 0.58m,
                    CostPerLitre = 27.03m,
                    LitresPer100Kilometres = 1.55m,
                    KilometresPerLitre = 64.59m
                },
                new StandardBankPetrolCardTransactionImport
                {
                    TransactionDate = new DateTime(2026, 9, 30, 0, 0, 0, DateTimeKind.Utc),
                    Description = "Admin Fee",
                    Odometer = 0,
                    DistanceKilometres = 0,
                    TotalAmount = 21.03m,
                    VatInclusiveAmount = 2.74m
                }
            ]
        };
    }

    private static StandardBankPetrolCardImport CreateReplacementImport()
    {
        return new StandardBankPetrolCardImport
        {
            StatementMonth = new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc),
            CompanyName = "UPDATED COMPANY",
            TotalAmount = 50m,
            Vehicle = new StandardBankPetrolCardVehicleImport
            {
                VehicleDescription = "Updated vehicle",
                RegistrationNumber = "UPDATED",
                OpeningOdometer = 1022,
                ClosingOdometer = 1100,
                DistanceTravelledKilometres = 78,
                TankCapacityLitres = 40m,
                FuelType = "Petrol"
            },
            Usage = new StandardBankPetrolCardUsageImport
            {
                KilometresCovered = 78,
                LitresFuelled = 2m,
                AverageLitresPer100Kilometres = 2.56m,
                AverageKilometresPerLitre = 39m
            },
            Transactions =
            [
                new StandardBankPetrolCardTransactionImport
                {
                    TransactionDate = new DateTime(2026, 9, 30, 0, 0, 0, DateTimeKind.Utc),
                    Description = "Replacement charge",
                    TotalAmount = 50m
                }
            ]
        };
    }

    private sealed class PlaintextDataEncryptor : IDataEncryptor
    {
        public string? Protect(string? plaintext, string purpose)
        {
            return plaintext;
        }

        public string? Unprotect(string? storedValue, string purpose)
        {
            return storedValue;
        }

        public string CreateLookup(string normalizedValue, string purpose)
        {
            return normalizedValue;
        }

        public IReadOnlyCollection<string> CreateLookupCandidates(string normalizedValue, string purpose)
        {
            return [normalizedValue];
        }
    }
}
