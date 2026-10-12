using System.Text;
using KMLabs.ZakaInsights.Contracts.Events;
using KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Context;
using KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Entities;
using KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Enums;
using KMLabs.ZakaInsights.Domain.Providers;
using KMLabs.ZakaInsights.DocumentsImporter.Statements.Banks.Discovery.Importers;
using KMLabs.ZakaInsights.DocumentsImporter.Statements.Banks.Discovery.Parser;
using KMLabs.ZakaInsights.DocumentsImporter.Statements.Core.Models;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using NSubstitute;

namespace KMLabs.ZakaInsights.Application.Tests.Providers;

public sealed class CreditCardTransactionImportEventTests
{
    private const string UserId = "user-1";

    [Test]
    public async Task DiscoveryImporter_CreditCardTransactions_PublishesRawActivityAfterPersistence()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = new DiscoveryBankDbContext(
            new DbContextOptionsBuilder<DiscoveryBankDbContext>()
                .UseSqlite(connection)
                .Options,
            new Services.TestDataEncryptor());
        await db.Database.EnsureCreatedAsync();
        await SeedAccountAndStatementAsync(db, DiscoveryAccountType.CreditCard);
        var publisher = Substitute.For<IIntegrationEventPublisher>();
        CreditCardTransactionsImportedEvent? published = null;
        publisher.PublishAsync(
                Arg.Any<CreditCardTransactionsImportedEvent>(),
                Arg.Any<CancellationToken>())
            .Returns(async call =>
            {
                Assert.That(await db.Transactions.CountAsync(), Is.EqualTo(2));
                published = call.Arg<CreditCardTransactionsImportedEvent>();
            });
        var importer = new DiscoveryCsvTransactionImporter(
            new DiscoveryCsvTransactionParser(),
            db,
            publisher);
        await using var stream = CreateTransactionsCsv();

        await importer.ImportAsync(
            stream,
            UserId,
            new StatementImportOptions("DiscoveryBank_2914_20260501_20260516.csv"));

        Assert.Multiple(() =>
        {
            Assert.That(published, Is.Not.Null);
            Assert.That(published!.UserId, Is.EqualTo(UserId));
            Assert.That(published.Provider, Is.EqualTo(FinancialProviders.DiscoveryKey));
            Assert.That(published.AccountNumber, Is.EqualTo("2914"));
            Assert.That(
                published.DataThrough,
                Is.EqualTo(new DateTime(2026, 5, 16, 0, 0, 0, DateTimeKind.Utc)));
            Assert.That(published.DebitAmount, Is.EqualTo(1_250.50m));
            Assert.That(published.CreditAmount, Is.EqualTo(300m));
        });
    }

    [Test]
    public async Task DiscoveryImporter_TransactionAccountTransactions_DoesNotPublishCreditCardEvent()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = new DiscoveryBankDbContext(
            new DbContextOptionsBuilder<DiscoveryBankDbContext>()
                .UseSqlite(connection)
                .Options,
            new Services.TestDataEncryptor());
        await db.Database.EnsureCreatedAsync();
        await SeedAccountAndStatementAsync(db, DiscoveryAccountType.TransactionAccount);
        var publisher = Substitute.For<IIntegrationEventPublisher>();
        var importer = new DiscoveryCsvTransactionImporter(
            new DiscoveryCsvTransactionParser(),
            db,
            publisher);
        await using var stream = CreateTransactionsCsv();

        await importer.ImportAsync(
            stream,
            UserId,
            new StatementImportOptions("DiscoveryBank_2914_20260501_20260516.csv"));

        await publisher.DidNotReceive().PublishAsync(
            Arg.Any<CreditCardTransactionsImportedEvent>(),
            Arg.Any<CancellationToken>());
    }

    private static async Task SeedAccountAndStatementAsync(
        DiscoveryBankDbContext db,
        DiscoveryAccountType accountType)
    {
        var account = new DiscoveryAccount
        {
            AccountNumber = "2914",
            Name = accountType == DiscoveryAccountType.CreditCard
                ? "Gold Credit Card"
                : "Transaction Account",
            UserId = UserId,
            AccountType = accountType
        };
        db.Accounts.Add(account);
        await db.SaveChangesAsync();

        DiscoveryStatementBase statement = accountType == DiscoveryAccountType.CreditCard
            ? new DiscoveryCreditCardStatement
            {
                CreditLimit = 40_000m,
                MinimumAmountDue = 500m,
                FullPaymentDue = 2_000m,
                PaymentDate = new DateTime(2026, 5, 25)
            }
            : new DiscoveryTransactionAccountStatement();
        statement.AccountId = account.Id;
        statement.Name = account.Name;
        statement.StatementDate = new DateTime(2026, 5, 1);
        statement.PeriodFrom = new DateTime(2026, 4, 1);
        statement.PeriodTo = new DateTime(2026, 4, 30);
        statement.CreatedAtUtc = new DateTime(2026, 5, 1, 0, 0, 0, DateTimeKind.Utc);
        statement.OpeningBalance = -1_000m;
        statement.ClosingBalance = -2_000m;
        db.Statements.Add(statement);
        await db.SaveChangesAsync();
    }

    private static MemoryStream CreateTransactionsCsv()
    {
        const string csv =
            "Value Date,Type,Description,Amount\n" +
            "2026-05-10,Card on file,Purchase,-1250.50\n" +
            "2026-05-12,Payment,Payment,300.00\n";

        return new MemoryStream(Encoding.UTF8.GetBytes(csv));
    }
}
