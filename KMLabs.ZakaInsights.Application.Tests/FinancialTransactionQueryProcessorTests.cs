using KMLabs.ZakaInsights.Application.Providers;
using KMLabs.ZakaInsights.DTOs.Financial;

namespace KMLabs.ZakaInsights.Application.Tests;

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
