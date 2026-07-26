using KMLabs.ZakaInsights.Application.Providers;
using KMLabs.ZakaInsights.DTOs.Banking.Capitec;
using KMLabs.ZakaInsights.DTOs.Banking.Discovery;

namespace KMLabs.ZakaInsights.Application.Tests;

public sealed class BudgetTransactionQueryProcessorTests
{
    [Test]
    public void ExcludeSplitParents_KeepsOnlyCapitecSplitChildren()
    {
        var parent = CreateCapitecTransaction(1, 100m) with { IsSplitParent = true };
        var firstChild = CreateCapitecTransaction(2, 40m) with { ParentTransactionId = 1 };
        var secondChild = CreateCapitecTransaction(3, 60m) with { ParentTransactionId = 1 };

        var result = BudgetTransactionQueryProcessor
            .ExcludeSplitParents([parent, firstChild, secondChild])
            .ToList();

        Assert.Multiple(() =>
        {
            Assert.That(result.Select(transaction => transaction.Id), Is.EqualTo(new[] { 2, 3 }));
            Assert.That(result.Sum(transaction => Math.Abs(transaction.MoneyOut ?? 0m)), Is.EqualTo(100m));
        });
    }

    [Test]
    public void ExcludeSplitParents_KeepsOnlyDiscoverySplitChildren()
    {
        var parent = CreateDiscoveryTransaction(1, 100m) with { IsSplitParent = true };
        var firstChild = CreateDiscoveryTransaction(2, 40m) with { ParentTransactionId = 1 };
        var secondChild = CreateDiscoveryTransaction(3, 60m) with { ParentTransactionId = 1 };

        var result = BudgetTransactionQueryProcessor
            .ExcludeSplitParents([parent, firstChild, secondChild])
            .ToList();

        Assert.Multiple(() =>
        {
            Assert.That(result.Select(transaction => transaction.Id), Is.EqualTo(new[] { 2, 3 }));
            Assert.That(result.Sum(transaction => Math.Abs(transaction.Amount)), Is.EqualTo(100m));
        });
    }

    [Test]
    public void ExcludeSplitParents_RemovesCapitecParentReferencedByChildrenWhenFlagIsMissing()
    {
        var parent = CreateCapitecTransaction(1, 100m);
        var firstChild = CreateCapitecTransaction(2, 40m) with { ParentTransactionId = 1 };
        var secondChild = CreateCapitecTransaction(3, 60m) with { ParentTransactionId = 1 };

        var result = BudgetTransactionQueryProcessor
            .ExcludeSplitParents([parent, firstChild, secondChild])
            .ToList();

        Assert.That(result.Select(transaction => transaction.Id), Is.EqualTo(new[] { 2, 3 }));
    }

    [Test]
    public void ExcludeSplitParents_RemovesDiscoveryParentReferencedByChildrenWhenFlagIsMissing()
    {
        var parent = CreateDiscoveryTransaction(1, 100m);
        var firstChild = CreateDiscoveryTransaction(2, 40m) with { ParentTransactionId = 1 };
        var secondChild = CreateDiscoveryTransaction(3, 60m) with { ParentTransactionId = 1 };

        var result = BudgetTransactionQueryProcessor
            .ExcludeSplitParents([parent, firstChild, secondChild])
            .ToList();

        Assert.That(result.Select(transaction => transaction.Id), Is.EqualTo(new[] { 2, 3 }));
    }

    private static CapitecBankTransaction CreateCapitecTransaction(int id, decimal moneyOut) =>
        new(
            id,
            "1234",
            new DateTime(2026, 7, 1),
            "Purchase",
            "Purchase",
            null,
            "General",
            "General",
            null,
            null,
            moneyOut,
            null,
            1000m);

    private static DiscoveryBankTransaction CreateDiscoveryTransaction(int id, decimal amount) =>
        new(
            id,
            "1234",
            new DateTime(2026, 7, 1),
            "Purchase",
            "Purchase",
            null,
            null,
            "Purchase",
            "Purchase",
            null,
            "Statement",
            amount,
            false);
}
