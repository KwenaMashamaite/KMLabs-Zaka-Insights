using KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Context;
using KMLabs.ZakaInsights.Contracts.Events;
using KMLabs.ZakaInsights.Domain.Providers;
using KMLabs.ZakaInsights.DocumentsImporter.Statements.Banks.Capitec.Models.Pdf;
using KMLabs.ZakaInsights.DocumentsImporter.Statements.Banks.Capitec.Persistance;
using KMLabs.ZakaInsights.DocumentsImporter.Statements.Banks.Discovery.Importers;
using KMLabs.ZakaInsights.DocumentsImporter.Statements.Banks.Discovery.Models.Pdf.Models;
using KMLabs.ZakaInsights.DocumentsImporter.Statements.Banks.Discovery.Parser;
using KMLabs.ZakaInsights.DocumentsImporter.Statements.Banks.Discovery.Reader;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using NSubstitute;
using CapitecTransaction = KMLabs.ZakaInsights.DocumentsImporter.Statements.Banks.Capitec.Models.Pdf.Transaction;
using DiscoveryStatement = KMLabs.ZakaInsights.DocumentsImporter.Statements.Banks.Discovery.Models.Pdf.Models.Statement;
using DiscoveryTransaction = KMLabs.ZakaInsights.DocumentsImporter.Statements.Banks.Discovery.Models.Pdf.Models.Transaction;

namespace KMLabs.ZakaInsights.Application.Tests.Providers;

public sealed class CreditCardStatementImportEventTests
{
    private const string UserId = "user-1";

    [Test]
    public async Task CapitecHandler_CreditCardStatement_PublishesRawFactsAfterPersistence()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = new CapitecBankDbContext(
            new DbContextOptionsBuilder<CapitecBankDbContext>()
                .UseSqlite(connection)
                .Options,
            new Services.TestDataEncryptor());
        await db.Database.EnsureCreatedAsync();
        var publisher = Substitute.For<IIntegrationEventPublisher>();
        CreditCardStatementImportedEvent? published = null;
        publisher.PublishAsync(
                Arg.Any<CreditCardStatementImportedEvent>(),
                Arg.Any<CancellationToken>())
            .Returns(async call =>
            {
                Assert.That(await db.Statements.CountAsync(), Is.EqualTo(1));
                published = call.Arg<CreditCardStatementImportedEvent>();
            });
        var handler = new CapitecStatementHandler(db, publisher);
        var statement = new KMLabs.ZakaInsights.DocumentsImporter.Statements.Banks.Capitec.Models.Pdf.Statement
        {
            AccountNumber = "CAP-8467",
            AccountName = "Global One Credit",
            AccountType = "Credit Card",
            FromDate = new DateTime(2026, 5, 1),
            ToDate = new DateTime(2026, 5, 31),
            PrintDate = new DateTime(2026, 6, 1),
            OpeningBalance = -5_000m,
            ClosingBalance = -6_250m,
            AvailableBalance = 18_750m,
            Transactions =
            [
                new CapitecTransaction
                {
                    Date = new DateTime(2026, 5, 5),
                    Description = "Purchase",
                    Classification = "Card Purchase",
                    MoneyOut = 1_250m,
                    Balance = -6_250m
                }
            ]
        };

        await handler.HandleAsync(statement, UserId);

        Assert.Multiple(() =>
        {
            Assert.That(published, Is.Not.Null);
            Assert.That(published!.UserId, Is.EqualTo(UserId));
            Assert.That(published.Provider, Is.EqualTo(FinancialProviders.CapitecKey));
            Assert.That(published.AccountNumber, Is.EqualTo("CAP-8467"));
            Assert.That(published.AccountName, Is.EqualTo("Global One Credit"));
            Assert.That(published.StatementPeriodEnd, Is.EqualTo(new DateTime(2026, 5, 31, 0, 0, 0, DateTimeKind.Utc)));
            Assert.That(published.ClosingBalance, Is.EqualTo(-6_250m));
            Assert.That(published.CreditLimit, Is.Null);
            Assert.That(published.AvailableBalance, Is.EqualTo(18_750m));
        });
    }

    [Test]
    public async Task DiscoveryImporter_CreditCardStatement_PublishesRawFactsAfterPersistence()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = new DiscoveryBankDbContext(
            new DbContextOptionsBuilder<DiscoveryBankDbContext>()
                .UseSqlite(connection)
                .Options,
            new Services.TestDataEncryptor());
        await db.Database.EnsureCreatedAsync();
        var extract = new DiscoveryPdfExtract();
        extract.Lines.AddRange(
        [
            "Discovery credit card statement",
            "TAX INVOICE",
            "Statement number",
            "Statement date",
            "Statement period",
            "Your account summary",
            "Transaction timeline",
            "Discovery Bank Limited"
        ]);
        var parsed = new DiscoveryStatement
        {
            AccountNumber = "DIS-2914",
            Name = "Gold Credit Card",
            StatementDate = new DateTime(2026, 5, 1),
            PeriodFrom = new DateTime(2026, 4, 1),
            PeriodTo = new DateTime(2026, 4, 30),
            OpeningBalance = -10_000m,
            ClosingBalance = -12_170.50m,
            IsCredit = true,
            CreditLimit = 40_000m,
            MinimumDue = 1_000m,
            FullPaymentDue = 12_170.50m,
            PaymentDate = new DateTime(2026, 5, 25),
            Transactions =
            [
                new DiscoveryTransaction
                {
                    Date = new DateTime(2026, 4, 8),
                    Type = "Card purchase",
                    Details = "Purchase",
                    Amount = 2_170.50m
                }
            ]
        };
        var reader = Substitute.For<IDiscoveryPdfReader>();
        reader.Read(Arg.Any<Stream>()).Returns(extract);
        var parser = Substitute.For<IDiscoveryPdfParser>();
        parser.Parse(extract).Returns(parsed);
        var publisher = Substitute.For<IIntegrationEventPublisher>();
        CreditCardStatementImportedEvent? published = null;
        publisher.PublishAsync(
                Arg.Any<CreditCardStatementImportedEvent>(),
                Arg.Any<CancellationToken>())
            .Returns(async call =>
            {
                Assert.That(await db.CreditCardStatements.CountAsync(), Is.EqualTo(1));
                published = call.Arg<CreditCardStatementImportedEvent>();
            });
        var importer = new DiscoveryPdfStatementImporter(reader, parser, db, publisher);

        await importer.ImportAsync(new MemoryStream([1]), UserId);

        Assert.Multiple(() =>
        {
            Assert.That(published, Is.Not.Null);
            Assert.That(published!.UserId, Is.EqualTo(UserId));
            Assert.That(published.Provider, Is.EqualTo(FinancialProviders.DiscoveryKey));
            Assert.That(published.AccountNumber, Is.EqualTo("DIS-2914"));
            Assert.That(published.AccountName, Is.EqualTo("Gold Credit Card"));
            Assert.That(published.StatementPeriodEnd, Is.EqualTo(new DateTime(2026, 4, 30, 0, 0, 0, DateTimeKind.Utc)));
            Assert.That(published.ClosingBalance, Is.EqualTo(-12_170.50m));
            Assert.That(published.CreditLimit, Is.EqualTo(40_000m));
            Assert.That(published.AvailableBalance, Is.Null);
        });
    }
}
