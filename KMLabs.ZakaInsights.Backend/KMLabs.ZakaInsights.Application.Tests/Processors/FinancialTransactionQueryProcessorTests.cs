using System.Text.Json;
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
                return [new TransferMatchPair(0, 1)];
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
            _ => [new TransferMatchPair(0, 1)]);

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
            crossBankTransferMatcher: _ => [new TransferMatchPair(0, 1)]);

        Assert.Multiple(() =>
        {
            Assert.That(result.Transactions, Has.All.Property("IsMatchedInternalTransfer").True);
            Assert.That(result.Transactions, Has.All.Property("IsMatchedCrossBankTransfer").True);
            Assert.That(result.Transactions[0].TransferMatchId, Is.Not.Null);
            Assert.That(result.Transactions[1].TransferMatchId, Is.EqualTo(result.Transactions[0].TransferMatchId));
        });
    }

    [Test]
    public void Process_WithRepeatedAmounts_AssignsIdsFromActualPairsAndPreservesSummaries()
    {
        var first = CreateTransaction(1, "First outgoing", "Transfer", 250m) with { Provider = "Capitec" };
        var second = CreateTransaction(2, "Second outgoing", "Transfer", 250m) with { Provider = "Capitec" };
        var firstIncoming = CreateTransaction(1, "First incoming", "Transfer", 0m) with
        {
            Provider = "Discovery",
            MoneyIn = 250m,
            MoneyOut = null
        };
        var secondIncoming = firstIncoming with { Id = 2, Description = "Second incoming" };
        var purchase = CreateTransaction(3, "Purchase", "Food", 80m);

        var result = FinancialTransactionQueryProcessor.Process(
            [first, second, secondIncoming, firstIncoming, purchase],
            new ZInTransactionFilter(),
            crossBankTransferMatcher: _ => [new TransferMatchPair(0, 3), new TransferMatchPair(1, 2)]);
        var reordered = FinancialTransactionQueryProcessor.Process(
            [firstIncoming, secondIncoming, first, second, purchase],
            new ZInTransactionFilter(),
            crossBankTransferMatcher: _ => [new TransferMatchPair(3, 1), new TransferMatchPair(2, 0)]);

        var firstId = result.Transactions[0].TransferMatchId;
        var secondId = result.Transactions[1].TransferMatchId;
        Assert.Multiple(() =>
        {
            Assert.That(firstId, Is.Not.Null);
            Assert.That(secondId, Is.Not.Null.And.Not.EqualTo(firstId));
            Assert.That(result.Transactions[3].TransferMatchId, Is.EqualTo(firstId));
            Assert.That(result.Transactions[2].TransferMatchId, Is.EqualTo(secondId));
            Assert.That(reordered.Transactions[0].TransferMatchId, Is.EqualTo(firstId));
            Assert.That(reordered.Transactions[1].TransferMatchId, Is.EqualTo(secondId));
            Assert.That(result.Transactions[4].TransferMatchId, Is.Null);
            Assert.That(result.Summaries.Single(summary => summary.Name == "Net movement").Total, Is.EqualTo(-80m));
        });
    }

    [Test]
    public void Process_WhenRulesMatchTheSameRow_AllConnectedRowsShareAnId()
    {
        var outgoing = CreateTransaction(1, "Outgoing", "Transfer", 250m);
        var incoming = CreateTransaction(2, "Incoming", "Transfer", 0m) with { MoneyIn = 250m, MoneyOut = null };
        var otherIncoming = incoming with { Id = 3, Description = "Other incoming" };

        var result = FinancialTransactionQueryProcessor.Process(
            [outgoing, incoming, otherIncoming],
            new ZInTransactionFilter(),
            _ => [new TransferMatchPair(0, 1), new TransferMatchPair(0, 2)]);

        Assert.That(result.Transactions[0].TransferMatchId, Is.Not.Null);
        Assert.That(result.Transactions.Select(transaction => transaction.TransferMatchId).Distinct().Single(),
            Is.EqualTo(result.Transactions[0].TransferMatchId));
    }

    [Test]
    public void Process_WithBuiltInCrossBankPair_SerializesSharedIdOnlyForMatchedRows()
    {
        var source = CreateTransaction(1, "Banking app external payment: Discovery Bank Acc", "Transfer", 250m)
            with { Provider = "capitec" };
        var destination = CreateTransaction(2, "Incoming transfer", "Transfer", 0m) with
        {
            Provider = "discovery",
            MoneyIn = 250m,
            MoneyOut = null
        };
        var purchase = CreateTransaction(3, "Purchase", "Food", 80m);

        var result = FinancialTransactionQueryProcessor.Process(
            [source, destination, purchase],
            new ZInTransactionFilter(),
            crossBankTransferMatcher: CrossBankTransferMatcher.FindPairs);

        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        var rows = JsonSerializer.SerializeToElement(result.Transactions, options);
        var legacyRows = JsonSerializer.Deserialize<LegacyTransaction[]>(rows, options);

        Assert.Multiple(() =>
        {
            Assert.That(rows[0].GetProperty("transferMatchId").GetString(), Is.Not.Null.And.Not.Empty);
            Assert.That(rows[1].GetProperty("transferMatchId").GetString(),
                Is.EqualTo(rows[0].GetProperty("transferMatchId").GetString()));
            Assert.That(rows[2].TryGetProperty("transferMatchId", out _), Is.False);
            Assert.That(legacyRows, Is.EqualTo(new[]
            {
                new LegacyTransaction(1, true, true),
                new LegacyTransaction(2, true, true),
                new LegacyTransaction(3, false, false)
            }));
        });
    }

    private sealed record LegacyTransaction(int Id, bool IsMatchedInternalTransfer, bool IsMatchedCrossBankTransfer);

    [Test]
    public void Process_IgnoresMatcherIndexesOutsideReportableInput()
    {
        var first = CreateTransaction(1, "First", "Food", 40m);
        var second = CreateTransaction(2, "Second", "Home", 60m);

        var result = FinancialTransactionQueryProcessor.Process(
            [first, second],
            new ZInTransactionFilter(),
            _ => [new TransferMatchPair(-1, 0), new TransferMatchPair(1, 99), new TransferMatchPair(0, 0)]);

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
