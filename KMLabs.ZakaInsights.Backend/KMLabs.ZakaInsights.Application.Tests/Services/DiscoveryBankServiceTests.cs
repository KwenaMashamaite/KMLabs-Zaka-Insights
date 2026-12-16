using AutoMapper;
using KMLabs.ZakaInsights.Application.Exceptions;
using KMLabs.ZakaInsights.Application.Mapping;
using KMLabs.ZakaInsights.Application.Security;
using KMLabs.ZakaInsights.Application.Services;
using KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Context;
using KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Entities;
using KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Enums;
using KMLabs.ZakaInsights.DocumentsImporter.Statements.Banks.Discovery.Enums;
using KMLabs.ZakaInsights.DocumentsImporter.Statements.Core.Exceptions;
using KMLabs.ZakaInsights.DocumentsImporter.Statements.Core.Enums;
using KMLabs.ZakaInsights.DocumentsImporter.Statements.Core.Models;
using KMLabs.ZakaInsights.DocumentsImporter.Statements.Interfaces;
using KMLabs.ZakaInsights.DTOs.Banking.Common;
using KMLabs.ZakaInsights.DTOs.Banking.Discovery;
using KMLabs.ZakaInsights.DTOs.Financial;
using KMLabs.ZakaInsights.DTOs.Statements;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace KMLabs.ZakaInsights.Application.Tests.Services;

public sealed class DiscoveryBankServiceTests
{
    private const string UserId = "user-1";
    private SqliteConnection _connection = null!;
    private DiscoveryBankDbContext _db = null!;
    private IStatementImportService _importService = null!;
    private DiscoveryBankService _service = null!;

    [SetUp]
    public async Task SetUp()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        await _connection.OpenAsync();
        var options = new DbContextOptionsBuilder<DiscoveryBankDbContext>()
            .UseSqlite(_connection)
            .Options;
        _db = new DiscoveryBankDbContext(options, new TestDataEncryptor());
        await _db.Database.EnsureCreatedAsync();
        _importService = Substitute.For<IStatementImportService>();
        var currentUser = Substitute.For<ICurrentUserContext>();
        currentUser.UserId.Returns(UserId);
        var mapperConfiguration = new MapperConfiguration(
            configuration => configuration.AddProfile<FinancialMappingProfile>(),
            NullLoggerFactory.Instance);
        _service = new DiscoveryBankService(
            _importService,
            _db,
            NullLogger<DiscoveryBankService>.Instance,
            currentUser,
            mapperConfiguration.CreateMapper());
    }

    [TearDown]
    public async Task TearDown()
    {
        await _db.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [Test]
    public async Task ImportOperations_DelegateCompletePdfAndCsvRequests()
    {
        await using var pdf = new MemoryStream([1, 2]);
        await using var csv = new MemoryStream([3, 4]);
        using var cancellationSource = new CancellationTokenSource();

        await _service.ImportStatementAsync(pdf, cancellationSource.Token);
        await _service.ImportTransactionsCsvAsync(csv, "transactions.csv", cancellationSource.Token);

        await _importService.Received(1).ImportAsync(
            StatementProvider.Discovery,
            DiscoveryStatementImportType.Pdf,
            pdf,
            UserId,
            null,
            cancellationSource.Token);
        await _importService.Received(1).ImportAsync(
            StatementProvider.Discovery,
            DiscoveryStatementImportType.Csv,
            csv,
            UserId,
            Arg.Is<StatementImportOptions>(options => options.FileName == "transactions.csv"),
            cancellationSource.Token);
    }

    [Test]
    public async Task ImportStatementsAsync_ContinuesAfterRecognizedFailuresAndReconcilesCounts()
    {
        var call = 0;
        _importService.ImportAsync(
                StatementProvider.Discovery,
                DiscoveryStatementImportType.Pdf,
                Arg.Any<Stream>(),
                UserId,
                null,
                Arg.Any<CancellationToken>())
            .Returns(_ =>
            {
                call++;
                return call switch
                {
                    2 => Task.FromException(new StatementImportValidationException("Invalid statement.")),
                    3 => Task.FromException(new DuplicateStatementRangeException("Duplicate range.", [])),
                    _ => Task.CompletedTask
                };
            });
        var files = new[]
        {
            new StatementImportFile("good.pdf", () => new MemoryStream([1])),
            new StatementImportFile("invalid.pdf", () => new MemoryStream([2])),
            new StatementImportFile("duplicate.pdf", () => new MemoryStream([3]))
        };

        var result = await _service.ImportStatementsAsync(files);

        Assert.Multiple(() =>
        {
            Assert.That(result.TotalCount, Is.EqualTo(3));
            Assert.That(result.ImportedCount, Is.EqualTo(1));
            Assert.That(result.FailedCount, Is.EqualTo(2));
            Assert.That(result.Files.Select(file => file.FileName), Is.EqualTo(
                new[] { "good.pdf", "invalid.pdf", "duplicate.pdf" }));
            Assert.That(result.Files.Select(file => file.Success), Is.EqualTo(
                new[] { true, false, false }));
            Assert.That(result.Files[1].Message, Is.EqualTo("Invalid statement."));
            Assert.That(result.Files[2].Message, Is.EqualTo("Duplicate range."));
        });
    }

    [Test]
    public async Task GetAccountsAsync_ReturnsOnlyCurrentUserWithLatestCreditFieldsAndHistory()
    {
        var account = await AddAccountAsync("1111", DiscoveryAccountType.CreditCard, "Card");
        var older = CreditStatement(
            account,
            new DateTime(2026, 5, 1),
            new DateTime(2026, 5, 31),
            10_000m,
            new DateTime(2026, 6, 1),
            10);
        var latest = CreditStatement(
            account,
            new DateTime(2026, 6, 1),
            new DateTime(2026, 6, 30),
            12_000m,
            new DateTime(2026, 7, 1),
            20);
        latest.OpeningBalance = -2_000m;
        latest.ClosingBalance = -3_000m;
        latest.MinimumAmountDue = 500m;
        latest.FullPaymentDue = 3_000m;
        latest.PaymentDate = new DateTime(2026, 7, 25);
        await AddAccountAsync("9999", DiscoveryAccountType.TransactionAccount, "Other", "other-user");
        _db.Statements.AddRange(older, latest);
        await _db.SaveChangesAsync();

        var result = await _service.GetAccountsAsync();

        var actual = result.Single();
        Assert.Multiple(() =>
        {
            Assert.That(actual.AccountNumber, Is.EqualTo("1111"));
            Assert.That(actual.AccountType, Is.EqualTo("CreditCard"));
            Assert.That(actual.CurrentBalance, Is.EqualTo(-3_000m));
            Assert.That(actual.OpeningBalance, Is.EqualTo(-2_000m));
            Assert.That(actual.CreditLimit, Is.EqualTo(12_000m));
            Assert.That(actual.MinimumAmountDue, Is.EqualTo(500m));
            Assert.That(actual.FullPaymentDue, Is.EqualTo(3_000m));
            Assert.That(actual.PaymentDate, Is.EqualTo(new DateTime(2026, 7, 25)));
            Assert.That(actual.StatementMonths, Is.EqualTo(
                new[] { new DateTime(2026, 6, 1), new DateTime(2026, 5, 1) }));
            Assert.That(actual.StatementHistory![0].DocumentId, Is.EqualTo(20));
        });
    }

    [TestCase("", "Name", "Account number is required.")]
    [TestCase("1111", "", "Account name is required.")]
    [TestCase("9999", "Name", "The selected account could not be found.")]
    public void UpdateAccountAsync_WithInvalidRequest_Throws(
        string accountNumber,
        string name,
        string message)
    {
        var exception = Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.UpdateAccountAsync(accountNumber, name));

        Assert.That(exception!.Message, Is.EqualTo(message));
    }

    [Test]
    public async Task UpdateAccountAsync_TrimsAndPersistsOwnedAccount()
    {
        await AddAccountAsync("1111", DiscoveryAccountType.TransactionAccount, "Old");

        var result = await _service.UpdateAccountAsync(" 1111 ", " Updated ");

        Assert.Multiple(() =>
        {
            Assert.That(result.Name, Is.EqualTo("Updated"));
            Assert.That(result.AccountType, Is.EqualTo("TransactionAccount"));
            Assert.That(_db.Accounts.Single().Name, Is.EqualTo("Updated"));
        });
    }

    [Test]
    public async Task DeleteStatementAsync_RemovesRequestedMonthAndLeavesOtherMonths()
    {
        var account = await AddAccountAsync("1111", DiscoveryAccountType.TransactionAccount, "Main");
        var june = TransactionStatement(account, new DateTime(2026, 6, 1), new DateTime(2026, 6, 30));
        var july = TransactionStatement(account, new DateTime(2026, 7, 1), new DateTime(2026, 7, 31));
        _db.Statements.AddRange(june, july);
        _db.Transactions.AddRange(
            Transaction(june, new DateTime(2026, 6, 15), "Purchase", "June", 50m, false),
            Transaction(july, new DateTime(2026, 7, 15), "Purchase", "July", 75m, false));
        await _db.SaveChangesAsync();
        _db.ChangeTracker.Clear();

        await _service.DeleteStatementAsync("1111", new DateTime(2026, 6, 10));

        Assert.Multiple(() =>
        {
            Assert.That(_db.Statements.Select(statement => statement.Id), Is.EqualTo(new[] { july.Id }));
            Assert.That(_db.Transactions.Single().Details, Is.EqualTo("July"));
        });
    }

    [Test]
    public async Task DeleteAccountAsync_RemovesOwnedAggregateButNotOtherUsers()
    {
        var owned = await AddAccountAsync("1111", DiscoveryAccountType.TransactionAccount, "Main");
        var other = await AddAccountAsync(
            "2222",
            DiscoveryAccountType.TransactionAccount,
            "Other",
            "other-user");
        _db.Statements.AddRange(
            TransactionStatement(owned, new DateTime(2026, 7, 1), new DateTime(2026, 7, 31)),
            TransactionStatement(other, new DateTime(2026, 7, 1), new DateTime(2026, 7, 31)));
        await _db.SaveChangesAsync();
        _db.ChangeTracker.Clear();

        await _service.DeleteAccountAsync("1111");

        Assert.That(_db.Accounts.Select(account => account.AccountNumber), Is.EqualTo(new[] { "2222" }));
    }

    [TestCase(0)]
    [TestCase(-1)]
    [TestCase(100.01)]
    public void SetCreditUtilizationTargetAsync_WithInvalidPercentage_Throws(decimal target)
    {
        var exception = Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.SetCreditUtilizationTargetAsync("1111", target));

        Assert.That(
            exception!.Message,
            Is.EqualTo("The utilization target must be greater than 0% and no more than 100%."));
    }

    [Test]
    public async Task CreditUtilizationOperations_ReturnDataAndPersistTarget()
    {
        var account = await AddAccountAsync("1111", DiscoveryAccountType.CreditCard, "Card");
        account.UtilizationTargetPercent = 20m;
        var statement = CreditStatement(
            account,
            new DateTime(2026, 7, 1),
            new DateTime(2026, 7, 31),
            10_000m);
        statement.ClosingBalance = -2_500m;
        statement.Transactions.Add(
            Transaction(statement, new DateTime(2026, 7, 10), "Purchase", "Market", 2_500m, false));
        _db.Statements.Add(statement);
        await _db.SaveChangesAsync();

        var result = await _service.GetCreditUtilizationAsync("1111");
        await _service.SetCreditUtilizationTargetAsync("1111", 30m);

        Assert.Multiple(() =>
        {
            Assert.That(result.CreditLimit, Is.EqualTo(10_000m));
            Assert.That(result.TargetPercent, Is.EqualTo(20m));
            Assert.That(result.Points.Last().UtilizedAmount, Is.EqualTo(2_500m));
            Assert.That(_db.Accounts.Single().UtilizationTargetPercent, Is.EqualTo(30m));
        });
    }

    [Test]
    public async Task CreditUtilizationOperations_WithNonCreditAccount_RejectBothOperations()
    {
        await AddAccountAsync("1111", DiscoveryAccountType.TransactionAccount, "Main");

        var readException = Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.GetCreditUtilizationAsync("1111"));
        var updateException = Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.SetCreditUtilizationTargetAsync("1111", 25m));

        Assert.Multiple(() =>
        {
            Assert.That(
                readException!.Message,
                Is.EqualTo("Credit utilization is only available for credit accounts."));
            Assert.That(
                updateException!.Message,
                Is.EqualTo("Utilization targets can only be set for credit accounts."));
        });
    }

    [Test]
    public async Task GetSavingsAccountsAsync_ReturnsOnlySavingsWithLatestBalanceSorted()
    {
        var second = await AddAccountAsync("2222", DiscoveryAccountType.SavingsAccount, "Zulu");
        var first = await AddAccountAsync("1111", DiscoveryAccountType.SavingsAccount, "Alpha");
        await AddAccountAsync("3333", DiscoveryAccountType.TransactionAccount, "Main");
        _db.Statements.AddRange(
            SavingsStatement(second, new DateTime(2026, 7, 1), new DateTime(2026, 7, 31), 800m),
            SavingsStatement(first, new DateTime(2026, 7, 1), new DateTime(2026, 7, 31), 500m));
        await _db.SaveChangesAsync();

        var result = await _service.GetSavingsAccountsAsync();

        Assert.Multiple(() =>
        {
            Assert.That(result.Select(item => item.AccountNumber), Is.EqualTo(new[] { "1111", "2222" }));
            Assert.That(result.Select(item => item.CurrentBalance), Is.EqualTo(new decimal[] { 500m, 800m }));
        });
    }

    [Test]
    public async Task GetTransactionsAsync_AppliesOwnershipOverridesFiltersAndSort()
    {
        var owned = await AddAccountAsync("1111", DiscoveryAccountType.CreditCard, "Card");
        var other = await AddAccountAsync("2222", DiscoveryAccountType.CreditCard, "Other", "other-user");
        var ownedStatement = CreditStatement(
            owned,
            new DateTime(2026, 7, 1),
            new DateTime(2026, 7, 31),
            10_000m);
        var otherStatement = CreditStatement(
            other,
            new DateTime(2026, 7, 1),
            new DateTime(2026, 7, 31),
            10_000m);
        var matching = Transaction(
            ownedStatement,
            new DateTime(2026, 7, 3),
            "Purchase",
            "Fuel",
            120m,
            false);
        matching.TypeOverride = "Food";
        matching.DetailsOverride = "Preferred market";
        matching.CardNumberMasked = "1234";
        _db.Statements.AddRange(ownedStatement, otherStatement);
        _db.Transactions.AddRange(
            matching,
            Transaction(ownedStatement, new DateTime(2026, 7, 2), "Purchase", "Other", 80m, false),
            Transaction(otherStatement, new DateTime(2026, 7, 4), "Purchase", "Preferred market", 120m, false));
        await _db.SaveChangesAsync();
        var filter = new DiscoveryBankTransactionFilter
        {
            AccountType = "CreditCard",
            AccountNumbers = ["1111"],
            FromDate = new DateTime(2026, 7, 1),
            ToDate = new DateTime(2026, 7, 31),
            Type = "Food",
            Details = "preferred",
            CardNumberMasked = "1234",
            IsCredit = false,
            MinimumAmount = 100m,
            MaximumAmount = 150m,
            Sort = new DiscoveryBankTransactionSort
            {
                SortBy = DiscoveryBankTransactionSortBy.Amount,
                Direction = TransactionSortDirection.Descending
            }
        };

        var result = await _service.GetTransactionsAsync(filter);

        var transaction = result.Single();
        Assert.Multiple(() =>
        {
            Assert.That(transaction.AccountNumber, Is.EqualTo("1111"));
            Assert.That(transaction.Type, Is.EqualTo("Food"));
            Assert.That(transaction.OriginalType, Is.EqualTo("Purchase"));
            Assert.That(transaction.Details, Is.EqualTo("Preferred market"));
            Assert.That(transaction.OriginalDetails, Is.EqualTo("Fuel"));
            Assert.That(transaction.CardNumberMasked, Is.EqualTo("1234"));
            Assert.That(transaction.Amount, Is.EqualTo(120m));
        });
    }

    [Test]
    public async Task GetTransactionsAsync_WithUnsupportedAccountType_ReturnsEmpty()
    {
        var result = await _service.GetTransactionsAsync(
            new DiscoveryBankTransactionFilter { AccountType = "Unsupported" });

        Assert.That(result, Is.Empty);
    }

    [Test]
    public async Task SaveAndRevertTransactionSplit_PersistChildrenWithDirectionAndCategories()
    {
        var account = await AddAccountAsync("1111", DiscoveryAccountType.TransactionAccount, "Main");
        var general = await AddTransactionTypeAsync("General");
        await AddTransactionTypeAsync("Food", UserId);
        await AddTransactionTypeAsync("Home", UserId);
        var statement = TransactionStatement(
            account,
            new DateTime(2026, 7, 1),
            new DateTime(2026, 7, 31));
        var parent = Transaction(
            statement,
            new DateTime(2026, 7, 10),
            "General",
            "Purchase",
            100m,
            false,
            general);
        _db.Statements.Add(statement);
        _db.Transactions.Add(parent);
        await _db.SaveChangesAsync();

        var children = await _service.SaveTransactionSplitAsync(
            parent.Id,
            [
                new SaveZInTransactionSplitChildRequest("Groceries", 40m, "Food"),
                new SaveZInTransactionSplitChildRequest("Household", 60m, "Home")
            ]);

        Assert.Multiple(() =>
        {
            Assert.That(children.Select(child => child.ParentTransactionId), Is.All.EqualTo(parent.Id));
            Assert.That(children.Select(child => child.Amount), Is.EqualTo(new[] { 40m, 60m }));
            Assert.That(children.Select(child => child.IsCredit), Is.All.False);
            Assert.That(children.Select(child => child.Type), Is.EqualTo(new[] { "Food", "Home" }));
        });

        var otherAccount = await AddAccountAsync("2222", DiscoveryAccountType.TransactionAccount, "Other", "other-user");
        var otherStatement = TransactionStatement(otherAccount, new DateTime(2026, 7, 1), new DateTime(2026, 7, 31));
        var foreignTransaction = Transaction(otherStatement, new DateTime(2026, 7, 10), "General", "Other purchase", 100m, false, general);
        _db.Transactions.Add(foreignTransaction);
        await _db.SaveChangesAsync();

        var expectedIds = new[] { parent.Id, children[0].Id, children[1].Id };
        var byParent = await _service.GetTransactionSplitAsync(parent.Id);
        var byChild = await _service.GetTransactionSplitAsync(children[0].Id);
        Assert.Multiple(() =>
        {
            Assert.That(byParent.Select(item => item.Id), Is.EqualTo(expectedIds));
            Assert.That(byChild.Select(item => item.Id), Is.EqualTo(expectedIds));
            Assert.That(byChild[0].IsSplitParent, Is.True);
            Assert.That(byChild.Select(item => item.AccountNumber), Is.All.EqualTo("1111"));
        });

        Assert.ThrowsAsync<TransactionSplitConflictException>(() => _service.SaveTransactionSplitAsync(
            parent.Id,
            [
                new SaveZInTransactionSplitChildRequest("First", 30m, "Food"),
                new SaveZInTransactionSplitChildRequest("Second", 70m, "Home")
            ],
            expectUnsplit: true));
        Assert.That((await _service.GetTransactionSplitAsync(parent.Id)).Select(item => item.Id), Is.EqualTo(expectedIds));
        Assert.That(await _service.GetTransactionSplitAsync(int.MaxValue), Is.Empty);
        Assert.That(await _service.GetTransactionSplitAsync(foreignTransaction.Id), Is.Empty);

        var edited = await _service.UpdateSplitTransactionAsync(
            children[0].Id,
            new UpdateZInSplitTransactionRequest("Fresh groceries", 40m, "Food"));
        Assert.Multiple(() =>
        {
            Assert.That(edited.Details, Is.EqualTo("Fresh groceries"));
            Assert.That(edited.Amount, Is.EqualTo(40m));
            Assert.That(edited.Type, Is.EqualTo("Food"));
        });

        var restored = await _service.RevertTransactionSplitAsync(parent.Id);
        var count = await _db.Transactions.CountAsync();
        Assert.Multiple(() =>
        {
            Assert.That(restored.Id, Is.EqualTo(parent.Id));
            Assert.That(count, Is.EqualTo(2));
        });
    }

    [Test]
    public async Task SaveTransactionSplitAsync_WithInvalidTotal_DoesNotPersistChildren()
    {
        var account = await AddAccountAsync("1111", DiscoveryAccountType.TransactionAccount, "Main");
        var general = await AddTransactionTypeAsync("General");
        var statement = TransactionStatement(
            account,
            new DateTime(2026, 7, 1),
            new DateTime(2026, 7, 31));
        var parent = Transaction(
            statement,
            new DateTime(2026, 7, 10),
            "General",
            "Purchase",
            100m,
            false,
            general);
        _db.Statements.Add(statement);
        _db.Transactions.Add(parent);
        await _db.SaveChangesAsync();

        Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.SaveTransactionSplitAsync(
                parent.Id,
                [
                    new SaveZInTransactionSplitChildRequest("One", 40m, "General"),
                    new SaveZInTransactionSplitChildRequest("Two", 50m, "General")
                ]));
        Assert.That(await _db.Transactions.CountAsync(), Is.EqualTo(1));
    }

    [Test]
    public async Task DescriptionAndCategoryOverrides_ApplyToMatchesAndRecordRuleAndHistory()
    {
        var account = await AddAccountAsync("1111", DiscoveryAccountType.TransactionAccount, "Main");
        var general = await AddTransactionTypeAsync("General");
        await AddTransactionTypeAsync("Food", UserId);
        var statement = TransactionStatement(
            account,
            new DateTime(2026, 7, 1),
            new DateTime(2026, 7, 31));
        var first = Transaction(
            statement,
            new DateTime(2026, 7, 1),
            "General",
            "Market",
            50m,
            false,
            general);
        var second = Transaction(
            statement,
            new DateTime(2026, 7, 2),
            "General",
            "Market",
            75m,
            false,
            general);
        _db.Statements.Add(statement);
        _db.Transactions.AddRange(first, second);
        await _db.SaveChangesAsync();

        await _service.UpdateTransactionDescriptionOverrideAsync(first.Id, "Food market", true);
        var updated = await _service.UpdateTransactionCategoryOverrideAsync(
            first.Id,
            "Food",
            true,
            true);

        _db.ChangeTracker.Clear();
        var stored = await _db.Transactions.OrderBy(transaction => transaction.Id).ToListAsync();
        var rules = await _service.GetTransactionOverrideRulesAsync();
        var history = await _service.GetTransactionOverrideHistoryAsync(first.Id);
        Assert.Multiple(() =>
        {
            Assert.That(stored.Select(transaction => transaction.DetailsOverride), Is.All.EqualTo("Food market"));
            Assert.That(stored.Select(transaction => transaction.TypeOverride), Is.All.EqualTo("Food"));
            Assert.That(updated.Type, Is.EqualTo("Food"));
            Assert.That(rules.Single().Description, Is.EqualTo("Market"));
            Assert.That(rules.Single().Category, Is.EqualTo("General"));
            Assert.That(rules.Single().OverrideCategory, Is.EqualTo("Food"));
            Assert.That(history.Select(item => item.Field), Does.Contain("Description"));
            Assert.That(history.Select(item => item.Field), Does.Contain("Category"));
        });

        await _service.ClearTransactionDescriptionOverrideAsync(first.Id, true);
        await _service.ClearTransactionCategoryOverrideAsync(first.Id, true);
        await _service.DeleteTransactionOverrideRuleAsync(rules.Single().Id);
        _db.ChangeTracker.Clear();
        Assert.Multiple(() =>
        {
            Assert.That(_db.Transactions.All(transaction => transaction.DetailsOverride == null), Is.True);
            Assert.That(_db.Transactions.All(transaction => transaction.TypeOverride == null), Is.True);
            Assert.That(_db.TransactionCategoryOverrideRules.Any(), Is.False);
        });
    }

    [Test]
    public async Task CustomCategoryOperations_TrimDeduplicateRenameAndDelete()
    {
        var created = await _service.CreateTransactionCategoryAsync(" Household ");
        var duplicate = await _service.CreateTransactionCategoryAsync("Household");
        var type = await _db.TransactionTypes.SingleAsync(item => item.UserId == UserId);

        var updated = await _service.UpdateCustomTransactionCategoryAsync(type.Id, " Home ");
        await _service.DeleteCustomTransactionCategoryAsync(type.Id);

        Assert.Multiple(() =>
        {
            Assert.That(created, Is.EqualTo("Household"));
            Assert.That(duplicate, Is.EqualTo("Household"));
            Assert.That(updated.Name, Is.EqualTo("Home"));
            Assert.That(_db.TransactionTypes.Any(item => item.UserId == UserId), Is.False);
        });
    }

    [Test]
    public async Task GetTransactionCategoriesAndDescriptions_ReturnDistinctSortedOwnedValues()
    {
        var account = await AddAccountAsync("1111", DiscoveryAccountType.TransactionAccount, "Main");
        var statement = TransactionStatement(
            account,
            new DateTime(2026, 7, 1),
            new DateTime(2026, 7, 31));
        _db.Statements.Add(statement);
        _db.Transactions.AddRange(
            Transaction(statement, new DateTime(2026, 7, 1), "Travel", "Zulu", 10m, false),
            Transaction(statement, new DateTime(2026, 7, 2), "Food", "Alpha", 20m, false),
            Transaction(statement, new DateTime(2026, 7, 3), "Food", "Alpha", 30m, false));
        await _db.SaveChangesAsync();

        var categories = await _service.GetTransactionCategoriesAsync();
        var descriptions = await _service.GetTransactionDescriptionsAsync();

        Assert.Multiple(() =>
        {
            Assert.That(categories, Is.EqualTo(new[] { "Food", "Travel" }));
            Assert.That(descriptions, Is.EqualTo(new[] { "Alpha", "Zulu" }));
        });
    }

    [Test]
    public async Task GetTransactionSummariesAsync_ExcludesInterAccountTransfersAndReconcilesTotals()
    {
        var main = await AddAccountAsync("00001234", DiscoveryAccountType.TransactionAccount, "Main");
        var savings = await AddAccountAsync("00005678", DiscoveryAccountType.SavingsAccount, "Savings");
        var mainStatement = TransactionStatement(
            main,
            new DateTime(2026, 7, 1),
            new DateTime(2026, 7, 31));
        var savingsStatement = SavingsStatement(
            savings,
            new DateTime(2026, 7, 1),
            new DateTime(2026, 7, 31),
            1_000m);
        var outgoing = Transaction(
            mainStatement,
            new DateTime(2026, 7, 10),
            "Transfer",
            "Inter account transfer to account 5678",
            250m,
            false);
        var incoming = Transaction(
            savingsStatement,
            outgoing.Date,
            "Transfer",
            "Inter account transfer from account 1234",
            250m,
            true);
        var purchase = Transaction(
            mainStatement,
            new DateTime(2026, 7, 11),
            "Food",
            "Market",
            80m,
            false);
        _db.Statements.AddRange(mainStatement, savingsStatement);
        _db.Transactions.AddRange(outgoing, incoming, purchase);
        await _db.SaveChangesAsync();

        var result = await _service.GetTransactionSummariesAsync(new DiscoveryBankTransactionFilter());

        Assert.Multiple(() =>
        {
            Assert.That(result.Single(summary => summary.Name == "Money out").Total, Is.EqualTo(80m));
            Assert.That(result.Single(summary => summary.Name == "Net movement").Total, Is.EqualTo(-80m));
            Assert.That(
                result.Single(summary => summary.Name == "Money out").Items.Single(),
                Is.EqualTo(new TransactionSummaryItem("Food", 80m)));
        });
    }

    [Test]
    public async Task TransactionNames_ApplyToMatchingTransactionsAndFutureRuleThenCanBeEditedAndDeleted()
    {
        var account = await AddAccountAsync("1111", DiscoveryAccountType.TransactionAccount, "Main");
        var statement = TransactionStatement(account, new DateTime(2026, 7, 1), new DateTime(2026, 7, 31));
        var first = Transaction(statement, new DateTime(2026, 7, 1), "Card purchase", "Recurring Card Purchase: VIRTUALDJ", 100m, false);
        var second = Transaction(statement, new DateTime(2026, 7, 2), "Card purchase", "Recurring Card Purchase: VIRTUALDJ", 100m, false);
        _db.Statements.Add(statement);
        _db.Transactions.AddRange(first, second);
        await _db.SaveChangesAsync();

        await _service.UpdateTransactionNameAsync(first.Id, " Virtual DJ ", true, true);

        var rule = (await _service.GetTransactionNameRulesAsync()).Single();
        Assert.Multiple(() =>
        {
            Assert.That(rule.Name, Is.EqualTo("Virtual DJ"));
            Assert.That(rule.Description, Is.EqualTo("Recurring Card Purchase: VIRTUALDJ"));
            Assert.That(rule.TransactionId, Is.Null);
            Assert.That(rule.ApplyToFutureTransactions, Is.True);
            Assert.That(_db.Transactions.Select(item => item.NameOverride), Is.EqualTo(new[] { "Virtual DJ", "Virtual DJ" }));
        });

        await _service.UpdateTransactionNameRuleAsync(rule.Id, "DJ subscription", false);

        Assert.That(_db.Transactions.Select(item => item.NameOverride), Is.EqualTo(new[] { "DJ subscription", "DJ subscription" }));

        await _service.DeleteTransactionNameRuleAsync(rule.Id);

        Assert.Multiple(() =>
        {
            Assert.That(_db.TransactionNameRules, Is.Empty);
            Assert.That(_db.Transactions.Select(item => item.NameOverride), Is.All.Null);
        });
    }

    [Test]
    public async Task DeleteUserDataAsync_RemovesOnlySpecifiedUsersBankData()
    {
        await AddAccountAsync("1111", DiscoveryAccountType.TransactionAccount, "Owned");
        await AddAccountAsync(
            "2222",
            DiscoveryAccountType.TransactionAccount,
            "Other",
            "other-user");
        await AddTransactionTypeAsync("Owned category", UserId);
        await AddTransactionTypeAsync("Other category", "other-user");
        _db.ChangeTracker.Clear();

        await _service.DeleteUserDataAsync(UserId);

        Assert.Multiple(() =>
        {
            Assert.That(_db.Accounts.Select(account => account.AccountNumber), Is.EqualTo(new[] { "2222" }));
            Assert.That(
                _db.TransactionTypes.Where(item => item.UserId != null).Select(item => item.UserId),
                Is.EqualTo(new[] { "other-user" }));
        });
    }

    private async Task<DiscoveryAccount> AddAccountAsync(
        string accountNumber,
        DiscoveryAccountType accountType,
        string name,
        string userId = UserId)
    {
        var account = new DiscoveryAccount
        {
            AccountNumber = accountNumber,
            AccountType = accountType,
            Name = name,
            UserId = userId
        };
        _db.Accounts.Add(account);
        await _db.SaveChangesAsync();
        return account;
    }

    private async Task<DiscoveryTransactionType> AddTransactionTypeAsync(
        string name,
        string? userId = null)
    {
        var type = new DiscoveryTransactionType { Name = name, UserId = userId };
        _db.TransactionTypes.Add(type);
        await _db.SaveChangesAsync();
        return type;
    }

    private static DiscoveryCreditCardStatement CreditStatement(
        DiscoveryAccount account,
        DateTime from,
        DateTime to,
        decimal creditLimit,
        DateTime? createdAt = null,
        int? documentId = null) =>
        new()
        {
            Account = account,
            Name = "Credit statement",
            StatementDate = DateTime.SpecifyKind(to, DateTimeKind.Utc),
            PeriodFrom = DateTime.SpecifyKind(from, DateTimeKind.Utc),
            PeriodTo = DateTime.SpecifyKind(to, DateTimeKind.Utc),
            OpeningBalance = 0m,
            ClosingBalance = 0m,
            CreditLimit = creditLimit,
            PaymentDate = DateTime.SpecifyKind(to.AddDays(20), DateTimeKind.Utc),
            CreatedAtUtc = createdAt ?? DateTime.UtcNow,
            DocumentId = documentId
        };

    private static DiscoveryTransactionAccountStatement TransactionStatement(
        DiscoveryAccount account,
        DateTime from,
        DateTime to) =>
        new()
        {
            Account = account,
            Name = "Transaction statement",
            StatementDate = DateTime.SpecifyKind(to, DateTimeKind.Utc),
            PeriodFrom = DateTime.SpecifyKind(from, DateTimeKind.Utc),
            PeriodTo = DateTime.SpecifyKind(to, DateTimeKind.Utc),
            OpeningBalance = 1_000m,
            ClosingBalance = 900m,
            CreatedAtUtc = DateTime.UtcNow
        };

    private static DiscoverySavingsAccountStatement SavingsStatement(
        DiscoveryAccount account,
        DateTime from,
        DateTime to,
        decimal closingBalance) =>
        new()
        {
            Account = account,
            Name = "Savings statement",
            StatementDate = DateTime.SpecifyKind(to, DateTimeKind.Utc),
            PeriodFrom = DateTime.SpecifyKind(from, DateTimeKind.Utc),
            PeriodTo = DateTime.SpecifyKind(to, DateTimeKind.Utc),
            OpeningBalance = closingBalance - 100m,
            ClosingBalance = closingBalance,
            CreatedAtUtc = DateTime.UtcNow
        };

    private static DiscoveryTransaction Transaction(
        DiscoveryStatementBase statement,
        DateTime date,
        string type,
        string details,
        decimal amount,
        bool isCredit,
        DiscoveryTransactionType? transactionType = null) =>
        new()
        {
            Statement = statement,
            Date = DateTime.SpecifyKind(date, DateTimeKind.Utc),
            Type = type,
            Details = details,
            Amount = amount,
            IsCredit = isCredit,
            TransactionType = transactionType,
            ImportSource = DiscoveryTransactionImportSource.statementFile
        };
}
