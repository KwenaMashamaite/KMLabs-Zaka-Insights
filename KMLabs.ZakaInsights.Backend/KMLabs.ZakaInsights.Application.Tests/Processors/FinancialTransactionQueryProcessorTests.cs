using KMLabs.ZakaInsights.Application.Providers;
using KMLabs.ZakaInsights.DTOs.Financial;

namespace KMLabs.ZakaInsights.Application.Tests.Processors;

public sealed class FinancialTransactionQueryProcessorTests
{
    [Test]
    public void Process_KeepsSplitParentVisibleButUsesChildrenForSummaries()
    {
        var parent = CreateTransaction(1, "Original purchase", "General", 100m) with
        {
            IsSplitParent = true
        };
        var food = CreateTransaction(2, "Groceries", "Food", 40m) with
        {
            ParentTransactionId = 1
        };
        var home = CreateTransaction(3, "Household", "Home", 60m) with
        {
            ParentTransactionId = 1
        };

        var result = FinancialTransactionQueryProcessor.Process(
            [parent, food, home],
            new ZInTransactionFilter());

        Assert.That(result.Transactions, Has.Count.EqualTo(3));
        var moneyOut = result.Summaries.Single(summary => summary.Name == "Money out");
        Assert.Multiple(() =>
        {
            Assert.That(moneyOut.Total, Is.EqualTo(100m));
            Assert.That(moneyOut.Items.Select(item => item.Name), Is.EquivalentTo(new[] { "Food", "Home" }));
            Assert.That(moneyOut.Items.Any(item => item.Name == "General"), Is.False);
        });
    }

    [Test]
    public void Process_DoesNotMatchSplitParentAsAnInternalTransfer()
    {
        var parent = CreateTransaction(1, "Original purchase", "General", 100m) with
        {
            IsSplitParent = true
        };
        var firstChild = CreateTransaction(2, "Child one", "Food", 40m) with { ParentTransactionId = 1 };
        var secondChild = CreateTransaction(3, "Child two", "Home", 60m) with { ParentTransactionId = 1 };
        var matcherInputCount = 0;

        var result = FinancialTransactionQueryProcessor.Process(
            [parent, firstChild, secondChild],
            new ZInTransactionFilter(),
            transactions =>
            {
                matcherInputCount = transactions.Count;
                return new HashSet<int> { 0 };
            });

        Assert.Multiple(() =>
        {
            Assert.That(matcherInputCount, Is.EqualTo(2));
            Assert.That(result.Transactions[0].IsMatchedInternalTransfer, Is.False);
            Assert.That(result.Transactions[1].IsMatchedInternalTransfer, Is.True);
        });
    }

    [Test]
    public void Process_UsesParentAgainAfterSplitIsReverted()
    {
        var result = FinancialTransactionQueryProcessor.Process(
            [CreateTransaction(1, "Original purchase", "General", 100m)],
            new ZInTransactionFilter());

        Assert.That(
            result.Summaries.Single(summary => summary.Name == "Money out").Total,
            Is.EqualTo(100m));
    }

    [Test]
    public void Process_AppliesFlowFiltersToMoneyInMoneyOutAndFees()
    {
        var income = CreateTransaction(1, "Salary", "Income", 0m) with
        {
            MoneyIn = 1_000m,
            MoneyOut = null
        };
        var purchase = CreateTransaction(2, "Purchase", "Food", 100m);
        var fee = CreateTransaction(3, "Fee", "Fees", 0m) with
        {
            MoneyOut = null,
            Fee = 15m
        };

        var moneyIn = FinancialTransactionQueryProcessor.Process(
            [income, purchase, fee],
            new ZInTransactionFilter { Flow = ZInTransactionFlow.MoneyIn });
        var moneyOut = FinancialTransactionQueryProcessor.Process(
            [income, purchase, fee],
            new ZInTransactionFilter { Flow = ZInTransactionFlow.MoneyOut });

        Assert.Multiple(() =>
        {
            Assert.That(moneyIn.Transactions.Select(transaction => transaction.Id), Is.EqualTo(new[] { 1 }));
            Assert.That(moneyOut.Transactions.Select(transaction => transaction.Id), Is.EqualTo(new[] { 2, 3 }));
        });
    }

    [Test]
    public void Process_WithSplitTransaction_UsesParentFeeAndChildAmountOnce()
    {
        var parent = CreateTransaction(1, "Parent", "Food", 100m) with
        {
            Fee = 5m,
            IsSplitParent = true
        };
        var firstChild = CreateTransaction(2, "Child one", "Food", 40m) with
        {
            ParentTransactionId = 1
        };
        var secondChild = CreateTransaction(3, "Child two", "Home", 60m) with
        {
            ParentTransactionId = 1
        };

        var result = FinancialTransactionQueryProcessor.Process(
            [parent, firstChild, secondChild],
            new ZInTransactionFilter());

        Assert.Multiple(() =>
        {
            Assert.That(result.Summaries.Single(summary => summary.Name == "Money out").Total, Is.EqualTo(100m));
            Assert.That(result.Summaries.Single(summary => summary.Name == "Fees").Total, Is.EqualTo(5m));
            Assert.That(result.Summaries.Single(summary => summary.Name == "Net movement").Total, Is.EqualTo(-105m));
        });
    }

    [Test]
    public void Process_WhenUnprocessedTransactionsAreDisabled_ExcludesRowsWithoutMoneyFields()
    {
        var unprocessed = CreateTransaction(1, "Unprocessed", "General", 0m) with
        {
            MoneyOut = null,
            Balance = 1_000m
        };
        var moneyIn = CreateTransaction(2, "Income", "Income", 0m) with
        {
            MoneyIn = 100m,
            MoneyOut = null
        };
        var fee = CreateTransaction(3, "Fee", "Fees", 0m) with
        {
            MoneyOut = null,
            Fee = 2m
        };

        var result = FinancialTransactionQueryProcessor.Process(
            [unprocessed, moneyIn, fee],
            new ZInTransactionFilter(),
            includeUnprocessedTransactions: false);

        Assert.Multiple(() =>
        {
            Assert.That(result.Transactions.Select(transaction => transaction.Id), Is.EqualTo(new[] { 2, 3 }));
            Assert.That(result.Summaries.Single(summary => summary.Name == "Money in").Total, Is.EqualTo(100m));
            Assert.That(result.Summaries.Single(summary => summary.Name == "Fees").Total, Is.EqualTo(2m));
        });
    }

    [Test]
    public void Process_AppliesAllAmountRangesInclusivelyUsingAbsoluteValues()
    {
        var matching = CreateTransaction(1, "Matching", "General", -100m) with
        {
            MoneyIn = -200m,
            Fee = -5m,
            Balance = -1_000m
        };
        var below = CreateTransaction(2, "Below", "General", 99m) with
        {
            MoneyIn = 199m,
            Fee = 4m,
            Balance = 999m
        };
        var above = CreateTransaction(3, "Above", "General", 101m) with
        {
            MoneyIn = 201m,
            Fee = 6m,
            Balance = 1_001m
        };
        var filter = new ZInTransactionFilter
        {
            MinimumAmount = 200m,
            MaximumAmount = 200m,
            MinimumMoneyIn = 200m,
            MaximumMoneyIn = 200m,
            MinimumMoneyOut = 100m,
            MaximumMoneyOut = 100m,
            MinimumFee = 5m,
            MaximumFee = 5m,
            MinimumBalance = 1_000m,
            MaximumBalance = 1_000m
        };

        var result = FinancialTransactionQueryProcessor.Process([matching, below, above], filter);

        Assert.That(result.Transactions, Is.EqualTo(new[] { matching }));
    }

    [Test]
    public void Process_ExcludesMatchedTransfersFromEverySummaryButKeepsThemVisible()
    {
        var outgoing = CreateTransaction(1, "Transfer out", "Transfer", 250m);
        var incoming = CreateTransaction(2, "Transfer in", "Transfer", 0m) with
        {
            MoneyIn = 250m,
            MoneyOut = null
        };
        var purchase = CreateTransaction(3, "Purchase", "Food", 80m);

        var result = FinancialTransactionQueryProcessor.Process(
            [outgoing, incoming, purchase],
            new ZInTransactionFilter(),
            _ => new HashSet<int> { 0, 1 });

        Assert.Multiple(() =>
        {
            Assert.That(result.Transactions, Has.Count.EqualTo(3));
            Assert.That(
                result.Transactions.Take(2),
                Has.All.Property("IsMatchedInternalTransfer").True);
            Assert.That(result.Summaries.Single(summary => summary.Name == "Money in").Total, Is.Zero);
            Assert.That(result.Summaries.Single(summary => summary.Name == "Money out").Total, Is.EqualTo(80m));
            Assert.That(result.Summaries.Single(summary => summary.Name == "Net movement").Total, Is.EqualTo(-80m));
        });
    }

    [Test]
    public void Process_WithCrossBankMatcher_MarksTransferTypeWithoutFrontendInference()
    {
        var outgoing = CreateTransaction(1, "Customer-defined source", "Transfer", 250m);
        var incoming = CreateTransaction(2, "Customer-defined destination", "Transfer", 0m) with
        {
            MoneyIn = 250m,
            MoneyOut = null
        };

        var result = FinancialTransactionQueryProcessor.Process(
            [outgoing, incoming],
            new ZInTransactionFilter(),
            crossBankTransferMatcher: _ => new HashSet<int> { 0, 1 });

        Assert.Multiple(() =>
        {
            Assert.That(result.Transactions, Has.All.Property("IsMatchedInternalTransfer").True);
            Assert.That(result.Transactions, Has.All.Property("IsMatchedCrossBankTransfer").True);
        });
    }

    [Test]
    public void Process_IgnoresMatcherIndexesOutsideReportableInput()
    {
        var first = CreateTransaction(1, "First", "Food", 40m);
        var second = CreateTransaction(2, "Second", "Home", 60m);

        var result = FinancialTransactionQueryProcessor.Process(
            [first, second],
            new ZInTransactionFilter(),
            _ => new HashSet<int> { -1, 2, 99 });

        Assert.Multiple(() =>
        {
            Assert.That(result.Transactions, Has.All.Property("IsMatchedInternalTransfer").False);
            Assert.That(result.Summaries.Single(summary => summary.Name == "Money out").Total, Is.EqualTo(100m));
        });
    }

    [Test]
    public void Process_BuildsCategoryItemsByAbsoluteTotalDescending()
    {
        var result = FinancialTransactionQueryProcessor.Process(
        [
            CreateTransaction(1, "Food one", "Food", 30m),
            CreateTransaction(2, "Home", "Home", 100m),
            CreateTransaction(3, "Food two", "Food", 40m)
        ],
            new ZInTransactionFilter());

        var moneyOut = result.Summaries.Single(summary => summary.Name == "Money out");
        Assert.Multiple(() =>
        {
            Assert.That(moneyOut.Total, Is.EqualTo(170m));
            Assert.That(moneyOut.Items.Select(item => item.Name), Is.EqualTo(new[] { "Home", "Food" }));
            Assert.That(moneyOut.Items.Select(item => item.Amount), Is.EqualTo(new[] { 100m, 70m }));
        });
    }

    [Test]
    public void Process_WithNoTransactions_ReturnsFourZeroSummaries()
    {
        var result = FinancialTransactionQueryProcessor.Process(
            [],
            new ZInTransactionFilter());

        Assert.Multiple(() =>
        {
            Assert.That(result.Transactions, Is.Empty);
            Assert.That(
                result.Summaries.Select(summary => summary.Name),
                Is.EqualTo(new[] { "Money in", "Money out", "Fees", "Net movement" }));
            Assert.That(result.Summaries, Has.All.Property("Total").EqualTo(0m));
            Assert.That(result.Summaries.SelectMany(summary => summary.Items), Is.Empty);
        });
    }

    private static ZInTransaction CreateTransaction(
        int id,
        string description,
        string category,
        decimal moneyOut) =>
        new(
            "capitec",
            id,
            "1234",
            new DateTime(2026, 7, 1),
            description,
            description,
            null,
            category,
            category,
            null,
            null,
            moneyOut,
            null,
            null,
            null,
            null);
}
