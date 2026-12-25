using AutoMapper;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Mapping;
using KMLabs.ZakaInsights.Application.Security;
using KMLabs.ZakaInsights.Application.Services;
using KMLabs.ZakaInsights.DataAccess.Documents.Enums;
using KMLabs.ZakaInsights.DocumentsImporter.Loans.CarFinance.Interfaces;
using KMLabs.ZakaInsights.DTOs.Features;
using KMLabs.ZakaInsights.DTOs.Settings;
using KMLabs.ZakaInsights.Application.Exceptions;
using NSubstitute;
using KMLabs.ZakaInsights.DataAccess.Interfaces;
using KMLabs.ZakaInsights.DataAccess.Loans.CarFinance.Context;
using KMLabs.ZakaInsights.DocumentsImporter.Loans.CarFinance.Providers.Volkswagen.Importers;
using KMLabs.ZakaInsights.DocumentsImporter.Loans.CarFinance.Providers.Volkswagen.Mapping;
using KMLabs.ZakaInsights.DocumentsImporter.Loans.CarFinance.Providers.Volkswagen.Parser;
using KMLabs.ZakaInsights.DocumentsImporter.Loans.CarFinance.Providers.Volkswagen.Reader;
using KMLabs.ZakaInsights.DocumentsImporter.Statements.Core.Exceptions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace KMLabs.ZakaInsights.Application.Tests.Providers.Loans.CarFinance;

public sealed class CarFinanceImportTests
{
    // Synthetic agreement; no customer statement content is included.
    private const string Example = """
        Volkswagen Financial Services South Africa
        TAX Invoice : ORIGINAL Date : 2026/01/31
        Account Number : 1234567890
        TAX Invoice Number : 12345
        Statement Period : 2026/01/01 - 2026/01/31
        Agreement Detail
        Account Number : 1234567890
        Instalment Sale
        Goods Description : SAMPLE VEHICLE
        Registration Number : TBA
        Original Capital Balance : 100,000.00
        Outstanding Capital Balance : 98,500.00
        Actual Contract Balance : 140,000.00
        Instalment Amount : 2,500.00
        Frequency of Instalment : Monthly
        Date Commenced : 2025/12/01
        Expiry Date : 2030/12/01
        Original Term (Months) : 60
        No of Remaining Instalments : 58
        Balloon / Residual : 20,000.00
        Advance Amount : 0.00
        Arrear Amount : 0.00
        Summary of Transactions for Statement Period
        Payments Received : 2,500.00
        Interest : 900.00
        Fees Levied : 100.00
        Instalment Details
        Instalment Due Date : 2026/02/01
        Instalment Due Amount : 2,500.00
        Amount Due : 2,500.00
        BALANCE BROUGHT FORWARD 2026/01/01 100,000.00 DR
        INTEREST 2026/01/10 900.00 DR 100,900.00 DR
        SERVICE FEE 2026/01/10 100.00 DR 101,000.00 DR
        PAYMENT 2026/01/20 2,500.00 CR 98,500.00 DR
        BALANCE CARRIED FORWARD 2026/01/31 98,500.00 DR
        """;

    [Test]
    public void ParsesPrincipalSeparatelyFromContractBalance()
    {
        var result = new VolkswagenCarFinancePdfParser().Parse(Example.Split('\n'));
        Assert.Multiple(() =>
        {
            Assert.That(result.OutstandingCapital, Is.EqualTo(98500m));
            Assert.That(result.ActualContractBalance, Is.EqualTo(140000m));
            Assert.That(result.RegistrationNumber, Is.Null);
            Assert.That(result.Transactions, Has.Count.EqualTo(3));
            Assert.That(result.Transactions.Last().IsCredit, Is.True);
            Assert.That(result.Transactions.Last().Balance, Is.EqualTo(98500m));
        });
    }

    [TestCase("Volkswagen Financial Services South Africa", "Unrelated provider")]
    [TestCase("Original Capital Balance :", "Unknown field :")]
    [TestCase("BALANCE CARRIED FORWARD 2026/01/31 98,500.00 DR", "BALANCE CARRIED FORWARD 2026/01/31 1.00 DR")]
    [TestCase("Account Number : 1234567890\nInstalment Sale", "Account Number : 9876543210\nInstalment Sale")]
    public void RejectsInvalidStatements(string existing, string replacement)
    {
        Assert.Throws<StatementImportValidationException>(() =>
            new VolkswagenCarFinancePdfParser().Parse(Example.Replace(existing, replacement).Split('\n')));
    }

    [Test]
    public async Task ImportIsOwnerScopedIdempotentAndRejectsOverlaps()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = new CarFinanceDbContext(
            new DbContextOptionsBuilder<CarFinanceDbContext>().UseSqlite(connection).Options, new TestEncryptor());
        await db.Database.EnsureCreatedAsync();
        var mapper = new MapperConfiguration(config => config.AddProfile<VolkswagenCarFinanceMappingProfile>(), NullLoggerFactory.Instance);
        mapper.AssertConfigurationIsValid();
        var parser = new VolkswagenCarFinancePdfParser();
        var importer = new VolkswagenCarFinancePdfImporter(db, new VolkswagenCarFinancePdfReader(), parser, mapper.CreateMapper());
        var parsed = parser.Parse(Example.Split('\n'));
        var first = await importer.ImportParsedAsync(parsed, "owner-a");
        Assert.That(await importer.ImportParsedAsync(parsed, "owner-a"), Is.EqualTo(first));
        Assert.That(await importer.ImportParsedAsync(parsed, "owner-b"), Is.Not.EqualTo(first));
        Assert.ThrowsAsync<StatementImportValidationException>(async () =>
            await importer.ImportParsedAsync(parsed with { InvoiceNumber = "999" }, "owner-a"));
        Assert.That(await db.Accounts.CountAsync(), Is.EqualTo(2));
        Assert.That(await db.Statements.CountAsync(), Is.EqualTo(2));
        Assert.That(await db.Transactions.CountAsync(), Is.EqualTo(6));
        Assert.That(await db.Statements.AllAsync(statement => statement.DocumentId == null), Is.True);
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task DocumentRetentionDoesNotControlStructuredProcessing(bool retain)
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = new CarFinanceDbContext(
            new DbContextOptionsBuilder<CarFinanceDbContext>().UseSqlite(connection).Options, new TestEncryptor());
        await db.Database.EnsureCreatedAsync();
        var mapping = new MapperConfiguration(config =>
        {
            config.AddProfile<VolkswagenCarFinanceMappingProfile>();
            config.AddProfile<CarFinanceMappingProfile>();
        }, NullLoggerFactory.Instance);
        mapping.AssertConfigurationIsValid();
        var parser = new VolkswagenCarFinancePdfParser();
        var importer = new VolkswagenCarFinancePdfImporter(db, new VolkswagenCarFinancePdfReader(), parser, mapping.CreateMapper());
        var parsed = parser.Parse(Example.Split('\n'));
        var provider = Substitute.For<ICarFinanceStatementImporter>();
        provider.Provider.Returns("volkswagen-financial-services");
        provider.ImportAsync(Arg.Any<Stream>(), "owner-a", Arg.Any<CancellationToken>())
            .Returns(_ => importer.ImportParsedAsync(parsed, "owner-a"));
        var documents = Substitute.For<IDocumentService>();
        documents.SaveAsync(Arg.Any<Stream>(), Arg.Any<string>(), Arg.Any<string>(), DocumentType.CarFinanceStatement,
            Arg.Any<string>(), provider.Provider, parsed.PeriodEnd, Arg.Any<CancellationToken>()).Returns(42);
        var settings = Substitute.For<IUserSettingsService>();
        settings.GetDocumentPasswordStatusAsync(Arg.Any<CancellationToken>()).Returns(new DocumentPasswordStatus(true));
        var features = Substitute.For<IFeatureAvailabilityService>();
        features.IsEnabledAsync(FeatureNames.PersistCarFinanceStatementDocuments, Arg.Any<CancellationToken>()).Returns(retain);
        var currentUser = Substitute.For<ICurrentUserContext>();
        currentUser.UserId.Returns("owner-a");
        var service = new CarFinanceDocumentImportService([provider], db, documents, settings, features, currentUser);

        using var stream = new MemoryStream([1, 2, 3]);
        await service.ImportAsync(stream, provider.Provider, "sample.pdf", "application/pdf");
        var finance = new CarFinanceService(db, currentUser, mapping.CreateMapper());
        var result = (await finance.GetAccountsAsync()).Single();
        Assert.That(result.LatestStatement.OutstandingCapital, Is.EqualTo(98500m));
        Assert.That(result.LatestStatement.DocumentId, Is.EqualTo(retain ? 42 : (int?)null));
        Assert.That(result.MaskedAccountNumber, Is.EqualTo("•••• 7890"));
        await documents.Received(retain ? 1 : 0).SaveAsync(Arg.Any<Stream>(), Arg.Any<string>(), Arg.Any<string>(),
            DocumentType.CarFinanceStatement, Arg.Any<string>(), Arg.Any<string>(), Arg.Any<DateTime>(), Arg.Any<CancellationToken>());
        Assert.That(await finance.GetTransactionsAsync(result.LatestStatement.Id), Has.Count.EqualTo(3));
        currentUser.UserId.Returns("owner-b");
        Assert.That(await finance.GetAccountsAsync(), Is.Empty);
        Assert.ThrowsAsync<KeyNotFoundException>(async () => await finance.GetStatementsAsync(result.Id));

        settings.GetDocumentPasswordStatusAsync(Arg.Any<CancellationToken>()).Returns(new DocumentPasswordStatus(false));
        Assert.ThrowsAsync<DocumentPasswordRequiredException>(async () =>
            await service.ImportAsync(stream, provider.Provider, "sample.pdf", "application/pdf"));
    }

    private sealed class TestEncryptor : IDataEncryptor
    {
        public string? Protect(string? plaintext, string purpose) => plaintext;
        public string? Unprotect(string? storedValue, string purpose) => storedValue;
        public string CreateLookup(string normalizedValue, string purpose) => normalizedValue;
        public IReadOnlyCollection<string> CreateLookupCandidates(string normalizedValue, string purpose) => [normalizedValue];
    }
}
