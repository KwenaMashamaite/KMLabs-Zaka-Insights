using AutoMapper;
using KMLabs.ZakaInsights.Application.Exceptions;
using KMLabs.ZakaInsights.Application.Mapping;
using KMLabs.ZakaInsights.Application.Security;
using KMLabs.ZakaInsights.Application.Services;
using KMLabs.ZakaInsights.DataAccess.Banks.Capitec.Entities;
using KMLabs.ZakaInsights.DocumentsImporter.Statements.Banks.Capitec.Enums;
using KMLabs.ZakaInsights.DocumentsImporter.Statements.Core.Exceptions;
using KMLabs.ZakaInsights.DocumentsImporter.Statements.Core.Enums;
using KMLabs.ZakaInsights.DocumentsImporter.Statements.Interfaces;
using KMLabs.ZakaInsights.DTOs.Banking.Capitec;
using KMLabs.ZakaInsights.DTOs.Banking.Common;
using KMLabs.ZakaInsights.DTOs.Financial;
using KMLabs.ZakaInsights.DTOs.Statements;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace KMLabs.ZakaInsights.Application.Tests.Services;

public sealed class CapitecBankServiceTests
{
    private const string UserId = "user-1";
    private SqliteConnection _connection = null!;
    private CapitecBankDbContext _db = null!;
    private IStatementImportService _importService = null!;
    private CapitecBankService _service = null!;

    [SetUp]
    public async Task SetUp()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        await _connection.OpenAsync();
        var options = new DbContextOptionsBuilder<CapitecBankDbContext>()
            .UseSqlite(_connection)
            .Options;
        _db = new CapitecBankDbContext(options, new TestDataEncryptor());
        await _db.Database.EnsureCreatedAsync();
        _importService = Substitute.For<IStatementImportService>();
        var currentUser = Substitute.For<ICurrentUserContext>();
        currentUser.UserId.Returns(UserId);
        var mapperConfiguration = new MapperConfiguration(
            configuration => configuration.AddProfile<FinancialMappingProfile>(),
            NullLoggerFactory.Instance);
        _service = new CapitecBankService(
            _importService,
            _db,
            NullLogger<CapitecBankService>.Instance,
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
    public async Task ImportStatementAsync_DelegatesCompleteCapitecPdfRequest()
    {
        await using var stream = new MemoryStream([1, 2, 3]);
        using var cancellationSource = new CancellationTokenSource();

        await _service.ImportStatementAsync(stream, cancellationSource.Token);

        await _importService.Received(1).ImportAsync(
            StatementProvider.Capitec,
            CapitecStatementImportType.Pdf,
            stream,
            UserId,
            null,
            cancellationSource.Token);
    }

    [Test]
    public async Task ImportStatementsAsync_ContinuesAfterRecognizedFailuresAndReconcilesCounts()
    {
        var call = 0;
        _importService.ImportAsync(
                StatementProvider.Capitec,
                CapitecStatementImportType.Pdf,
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
    public async Task GetAccountsAsync_ReturnsOnlyCurrentUserWithLatestStatementDataAndHistory()
    {
        var credit = await AddAccountAsync("1111", "Credit card", "My card");
        var older = AddStatement(
            credit,
            new DateTime(2026, 5, 1),
            new DateTime(2026, 5, 31),
            1_000m,
            -200m,
            800m,
            new DateTime(2026, 6, 1),
            10);
        var latest = AddStatement(
            credit,
            new DateTime(2026, 6, 1),
            new DateTime(2026, 6, 30),
            800m,
            -300m,
            700m,
            new DateTime(2026, 7, 1),
            20);
        var duplicateMonth = AddStatement(
            credit,
            new DateTime(2026, 6, 1),
            new DateTime(2026, 6, 30),
            850m,
            -250m,
            750m,
            new DateTime(2026, 6, 30),
            19);
        await AddAccountAsync("9999", "Transactional", "Other", "other-user");
        _db.Statements.AddRange(older, latest, duplicateMonth);
        await _db.SaveChangesAsync();

        var result = await _service.GetAccountsAsync();

        var account = result.Single();
        Assert.Multiple(() =>
        {
            Assert.That(account.AccountNumber, Is.EqualTo("1111"));
            Assert.That(account.CurrentBalance, Is.EqualTo(-250m));
            Assert.That(account.OpeningBalance, Is.EqualTo(850m));
            Assert.That(account.AvailableBalance, Is.EqualTo(750m));
            Assert.That(account.CreditLimit, Is.EqualTo(1_000m));
            Assert.That(account.StatementMonths, Is.EqualTo(
                new[] { new DateTime(2026, 6, 1), new DateTime(2026, 5, 1) }));
            Assert.That(account.StatementHistory, Has.Count.EqualTo(2));
            Assert.That(account.StatementHistory![0].DocumentId, Is.EqualTo(20));
        });
    }

    [TestCase("", "Name", "Account number is required.")]
    [TestCase("1111", " ", "Account name is required.")]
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
    public async Task UpdateAccountAsync_TrimsAndPersistsNameForOwnedAccount()
    {
        await AddAccountAsync("1111", "Transactional", "Old");

        var result = await _service.UpdateAccountAsync(" 1111 ", " New name ");

        Assert.Multiple(() =>
        {
            Assert.That(result.Name, Is.EqualTo("New name"));
            Assert.That(_db.Accounts.Single().Name, Is.EqualTo("New name"));
        });
    }

    [Test]
    public async Task DeleteStatementAsync_RemovesOnlyRequestedMonthAndItsTransactions()
    {
        var account = await AddAccountAsync("1111", "Transactional", "Main");
        var category = await AddClassificationAsync("Food");
        var june = AddStatement(account, new DateTime(2026, 6, 1), new DateTime(2026, 6, 30));
        var july = AddStatement(account, new DateTime(2026, 7, 1), new DateTime(2026, 7, 31));
        _db.Statements.AddRange(june, july);
        _db.Transactions.AddRange(
            Transaction(june, category, new DateTime(2026, 6, 15), "June", -50m),
            Transaction(july, category, new DateTime(2026, 7, 15), "July", -75m));
        await _db.SaveChangesAsync();

        await _service.DeleteStatementAsync("1111", new DateTime(2026, 6, 12));

        Assert.Multiple(() =>
        {
            Assert.That(_db.Statements.Select(statement => statement.Id), Is.EqualTo(new[] { july.Id }));
            Assert.That(_db.Transactions.Single().Description, Is.EqualTo("July"));
        });
    }

    [Test]
    public async Task DeleteAccountAsync_RemovesOwnedAggregateButNotOtherUsers()
    {
        var owned = await AddAccountAsync("1111", "Transactional", "Main");
        var other = await AddAccountAsync("2222", "Transactional", "Other", "other-user");
        _db.Statements.AddRange(
            AddStatement(owned, new DateTime(2026, 7, 1), new DateTime(2026, 7, 31)),
            AddStatement(other, new DateTime(2026, 7, 1), new DateTime(2026, 7, 31)));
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
    public async Task CreditUtilizationOperations_ValidateAccountTypeAndPersistTarget()
    {
        var account = await AddAccountAsync("1111", "Credit card", "Card");
        account.UtilizationTargetPercent = 20m;
        var statement = AddStatement(
            account,
            new DateTime(2026, 7, 1),
            new DateTime(2026, 7, 31),
            0m,
            -250m,
            750m);
        _db.Statements.Add(statement);
        await _db.SaveChangesAsync();

        var utilization = await _service.GetCreditUtilizationAsync("1111");
        await _service.SetCreditUtilizationTargetAsync("1111", 30m);

        Assert.Multiple(() =>
        {
            Assert.That(utilization.CreditLimit, Is.EqualTo(1_000m));
            Assert.That(utilization.TargetPercent, Is.EqualTo(20m));
            Assert.That(_db.Accounts.Single().UtilizationTargetPercent, Is.EqualTo(30m));
        });
    }

    [Test]
    public async Task CreditUtilizationOperations_WithNonCreditAccount_RejectBothOperations()
    {
        await AddAccountAsync("1111", "Transactional", "Main");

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
    public async Task GetTransactionsAsync_AppliesOwnershipOverridesFiltersAndSort()
    {
        var owned = await AddAccountAsync("1111", "Transactional", "Main");
        var other = await AddAccountAsync("2222", "Transactional", "Other", "other-user");
        var food = await AddClassificationAsync("Food");
        var travel = await AddClassificationAsync("Travel");
        var ownedStatement = AddStatement(owned, new DateTime(2026, 7, 1), new DateTime(2026, 7, 31));
        var otherStatement = AddStatement(other, new DateTime(2026, 7, 1), new DateTime(2026, 7, 31));
        _db.Statements.AddRange(ownedStatement, otherStatement);
        var overridden = Transaction(
            ownedStatement,
            travel,
            new DateTime(2026, 7, 3),
            "Fuel",
            -120m);
        overridden.DescriptionOverride = "Preferred fuel";
        overridden.CategoryOverride = "Food";
        _db.Transactions.AddRange(
            Transaction(ownedStatement, food, new DateTime(2026, 7, 2), "Market", -80m),
            overridden,
            Transaction(otherStatement, food, new DateTime(2026, 7, 4), "Market", -100m));
        await _db.SaveChangesAsync();
        var filter = new CapitecBankTransactionFilter
        {
            AccountNumbers = ["1111"],
            FromDate = new DateTime(2026, 7, 1),
            ToDate = new DateTime(2026, 7, 31),
            Description = "preferred",
            Classification = "Food",
            MinimumMoneyOut = 100m,
            MaximumMoneyOut = 150m,
            Sort = new CapitecBankTransactionSort
            {
                SortBy = CapitecBankTransactionSortBy.MoneyOut,
                Direction = TransactionSortDirection.Descending
            }
        };

        var result = await _service.GetTransactionsAsync(filter);

        var transaction = result.Single();
        Assert.Multiple(() =>
        {
            Assert.That(transaction.AccountNumber, Is.EqualTo("1111"));
            Assert.That(transaction.Description, Is.EqualTo("Preferred fuel"));
            Assert.That(transaction.OriginalDescription, Is.EqualTo("Fuel"));
            Assert.That(transaction.Classification, Is.EqualTo("Food"));
            Assert.That(transaction.OriginalClassification, Is.EqualTo("Travel"));
            Assert.That(transaction.MoneyOut, Is.EqualTo(-120m));
        });
    }

    [Test]
    public async Task SaveAndRevertTransactionSplit_PersistChildrenWithDirectionCategoriesAndFee()
    {
        var account = await AddAccountAsync("1111", "Transactional", "Main");
        var general = await AddClassificationAsync("General");
        await AddClassificationAsync("Food", UserId);
        await AddClassificationAsync("Home", UserId);
        var statement = AddStatement(account, new DateTime(2026, 7, 1), new DateTime(2026, 7, 31));
        var parent = Transaction(statement, general, new DateTime(2026, 7, 10), "Purchase", -100m);
        parent.Fee = -5m;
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
            Assert.That(children.Select(child => child.MoneyOut), Is.EqualTo(new decimal?[] { -40m, -60m }));
            Assert.That(children.Select(child => child.Classification), Is.EqualTo(new[] { "Food", "Home" }));
            Assert.That(children.Select(child => child.Fee), Is.EqualTo(new decimal?[] { -5m, null }));
        });

        var otherAccount = await AddAccountAsync("2222", "Transactional", "Other", "other-user");
        var otherStatement = AddStatement(otherAccount, new DateTime(2026, 7, 1), new DateTime(2026, 7, 31));
        var foreignTransaction = Transaction(otherStatement, general, new DateTime(2026, 7, 10), "Other purchase", -100m);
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
            Assert.That(edited.Description, Is.EqualTo("Fresh groceries"));
            Assert.That(edited.MoneyOut, Is.EqualTo(-40m));
            Assert.That(edited.Classification, Is.EqualTo("Food"));
        });

        var restored = await _service.RevertTransactionSplitAsync(parent.Id);
        var transactionCount = await _db.Transactions.CountAsync();
        Assert.Multiple(() =>
        {
            Assert.That(restored.Id, Is.EqualTo(parent.Id));
            Assert.That(transactionCount, Is.EqualTo(2));
        });
    }

    [Test]
    public async Task SaveTransactionSplitAsync_WithInvalidTotal_DoesNotPersistChildren()
    {
        var account = await AddAccountAsync("1111", "Transactional", "Main");
        var general = await AddClassificationAsync("General");
        var statement = AddStatement(account, new DateTime(2026, 7, 1), new DateTime(2026, 7, 31));
        var parent = Transaction(statement, general, new DateTime(2026, 7, 10), "Purchase", -100m);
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
    public async Task DescriptionAndCategoryOverrides_ApplyToMatchingTransactionsAndRecordRulesAndHistory()
    {
        var account = await AddAccountAsync("1111", "Transactional", "Main");
        var general = await AddClassificationAsync("General");
        await AddClassificationAsync("Food", UserId);
        var statement = AddStatement(account, new DateTime(2026, 7, 1), new DateTime(2026, 7, 31));
        var first = Transaction(statement, general, new DateTime(2026, 7, 1), "Market", -50m);
        var second = Transaction(statement, general, new DateTime(2026, 7, 2), "Market", -75m);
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
            Assert.That(stored.Select(transaction => transaction.DescriptionOverride), Is.All.EqualTo("Food market"));
            Assert.That(stored.Select(transaction => transaction.CategoryOverride), Is.All.EqualTo("Food"));
            Assert.That(updated.Classification, Is.EqualTo("Food"));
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
            Assert.That(
                _db.Transactions.All(transaction => transaction.DescriptionOverride == null),
                Is.True);
            Assert.That(
                _db.Transactions.All(transaction => transaction.CategoryOverride == null),
                Is.True);
            Assert.That(_db.TransactionCategoryOverrideRules.Any(), Is.False);
        });
    }

    [Test]
    public async Task CustomCategoryOperations_TrimDeduplicateRenameAndDelete()
    {
        var created = await _service.CreateTransactionCategoryAsync("  Household ");
        var duplicate = await _service.CreateTransactionCategoryAsync("Household");
        var category = await _db.Classifications.SingleAsync(item => item.UserId == UserId);

        var updated = await _service.UpdateCustomTransactionCategoryAsync(category.Id, " Home ");
        await _service.DeleteCustomTransactionCategoryAsync(category.Id);

        Assert.Multiple(() =>
        {
            Assert.That(created, Is.EqualTo("Household"));
            Assert.That(duplicate, Is.EqualTo("Household"));
            Assert.That(updated.Name, Is.EqualTo("Home"));
            Assert.That(_db.Classifications.Any(item => item.UserId == UserId), Is.False);
        });
    }

    [Test]
    public async Task GetTransactionCategoriesAndDescriptions_ReturnDistinctSortedOwnedValues()
    {
        var account = await AddAccountAsync("1111", "Transactional", "Main");
        var food = await AddClassificationAsync("Food");
        var travel = await AddClassificationAsync("Travel");
        var statement = AddStatement(account, new DateTime(2026, 7, 1), new DateTime(2026, 7, 31));
        _db.Statements.Add(statement);
        _db.Transactions.AddRange(
            Transaction(statement, travel, new DateTime(2026, 7, 1), "Zulu", -10m),
            Transaction(statement, food, new DateTime(2026, 7, 2), "Alpha", -20m),
            Transaction(statement, food, new DateTime(2026, 7, 3), "Alpha", -30m));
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
    public async Task GetTransactionSummariesAsync_ExcludesInternalTransfersAndReconcilesTotals()
    {
        var main = await AddAccountAsync("1111", "Transactional", "Main");
        var savings = await AddAccountAsync("2222", "Savings", "Savings");
        var transfer = await AddClassificationAsync("Transfer");
        var food = await AddClassificationAsync("Food");
        var mainStatement = AddStatement(main, new DateTime(2026, 7, 1), new DateTime(2026, 7, 31));
        var savingsStatement = AddStatement(savings, new DateTime(2026, 7, 1), new DateTime(2026, 7, 31));
        var outgoing = Transaction(
            mainStatement,
            transfer,
            new DateTime(2026, 7, 10),
            "Banking app transfer to savings account: transfer monthly",
            -250m);
        var incoming = Transaction(
            savingsStatement,
            transfer,
            outgoing.Date,
            "Banking app transfer received from main account: transfer monthly",
            0m);
        incoming.MoneyOut = null;
        incoming.MoneyIn = 250m;
        var purchase = Transaction(mainStatement, food, new DateTime(2026, 7, 11), "Market", -80m);
        purchase.Fee = -5m;
        _db.Statements.AddRange(mainStatement, savingsStatement);
        _db.Transactions.AddRange(outgoing, incoming, purchase);
        await _db.SaveChangesAsync();

        var result = await _service.GetTransactionSummariesAsync(new CapitecBankTransactionFilter());

        Assert.Multiple(() =>
        {
            Assert.That(result.Single(summary => summary.Name == "Money out").Total, Is.EqualTo(80m));
            Assert.That(result.Single(summary => summary.Name == "Fees").Total, Is.EqualTo(5m));
            Assert.That(result.Single(summary => summary.Name == "Net movement").Total, Is.EqualTo(-85m));
            Assert.That(
                result.Single(summary => summary.Name == "Money out").Items.Single(),
                Is.EqualTo(new TransactionSummaryItem("Food", 80m)));
        });
    }

    [Test]
    public async Task TransactionNames_ApplyToMatchingTransactionsAndFutureRuleThenCanBeEditedAndDeleted()
    {
        var account = await AddAccountAsync("1111", "Transactional", "Main");
        var category = await AddClassificationAsync("Entertainment");
        var statement = AddStatement(account, new DateTime(2026, 7, 1), new DateTime(2026, 7, 31));
        var first = Transaction(statement, category, new DateTime(2026, 7, 1), "Recurring Card Purchase: VIRTUALDJ", -100m);
        var second = Transaction(statement, category, new DateTime(2026, 7, 2), "Recurring Card Purchase: VIRTUALDJ", -100m);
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
        await AddAccountAsync("1111", "Transactional", "Owned");
        await AddAccountAsync("2222", "Transactional", "Other", "other-user");
        await AddClassificationAsync("Owned category", UserId);
        await AddClassificationAsync("Other category", "other-user");
        _db.ChangeTracker.Clear();

        await _service.DeleteUserDataAsync(UserId);

        Assert.Multiple(() =>
        {
            Assert.That(_db.Accounts.Select(account => account.AccountNumber), Is.EqualTo(new[] { "2222" }));
            Assert.That(
                _db.Classifications.Where(item => item.UserId != null).Select(item => item.UserId),
                Is.EqualTo(new[] { "other-user" }));
        });
    }

    private async Task<Account> AddAccountAsync(
        string accountNumber,
        string accountType,
        string name,
        string userId = UserId)
    {
        var type = await _db.AccountTypes.SingleOrDefaultAsync(item => item.Name == accountType);
        if (type == null)
        {
            type = new AccountType { Name = accountType };
            _db.AccountTypes.Add(type);
        }

        var account = new Account
        {
            AccountNumber = accountNumber,
            AccountType = type,
            Name = name,
            UserId = userId
        };
        _db.Accounts.Add(account);
        await _db.SaveChangesAsync();
        return account;
    }

    private async Task<Classification> AddClassificationAsync(string name, string? userId = null)
    {
        var classification = new Classification { Name = name, UserId = userId };
        _db.Classifications.Add(classification);
        await _db.SaveChangesAsync();
        return classification;
    }

    private static Statement AddStatement(
        Account account,
        DateTime from,
        DateTime to,
        decimal opening = 1_000m,
        decimal closing = 900m,
        decimal available = 900m,
        DateTime? createdAt = null,
        int? documentId = null) =>
        new()
        {
            Account = account,
            FromDate = DateTime.SpecifyKind(from, DateTimeKind.Utc),
            ToDate = DateTime.SpecifyKind(to, DateTimeKind.Utc),
            PrintDate = DateTime.SpecifyKind(to, DateTimeKind.Utc),
            OpeningBalance = opening,
            ClosingBalance = closing,
            AvailableBalance = available,
            CreatedAtUtc = createdAt ?? DateTime.UtcNow,
            DocumentId = documentId
        };

    private static Transaction Transaction(
        Statement statement,
        Classification classification,
        DateTime date,
        string description,
        decimal moneyOut) =>
        new()
        {
            Statement = statement,
            Classification = classification,
            Date = DateTime.SpecifyKind(date, DateTimeKind.Utc),
            Description = description,
            MoneyOut = moneyOut,
            Balance = 1_000m
        };
}
