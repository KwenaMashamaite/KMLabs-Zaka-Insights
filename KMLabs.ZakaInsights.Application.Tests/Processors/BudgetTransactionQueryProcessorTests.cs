using KMLabs.ZakaInsights.Application.Providers;
using KMLabs.ZakaInsights.DTOs.Banking.Capitec;
using KMLabs.ZakaInsights.DTOs.Banking.Discovery;

namespace KMLabs.ZakaInsights.Application.Tests.Processors;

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

    [Test]
    public void ExcludeSplitParents_WithOrdinaryCapitecTransactions_PreservesDataAndOrder()
    {
        var first = CreateCapitecTransaction(2, 25m);
        var second = CreateCapitecTransaction(1, 75m);

        var result = BudgetTransactionQueryProcessor
            .ExcludeSplitParents([first, second])
            .ToList();

        Assert.That(result, Is.EqualTo(new[] { first, second }));
    }

    [Test]
    public void ExcludeSplitParents_WithOrdinaryDiscoveryTransactions_PreservesDataAndOrder()
    {
        var first = CreateDiscoveryTransaction(2, 25m);
        var second = CreateDiscoveryTransaction(1, 75m);

        var result = BudgetTransactionQueryProcessor
            .ExcludeSplitParents([first, second])
            .ToList();

        Assert.That(result, Is.EqualTo(new[] { first, second }));
    }

    [Test]
    public void ExcludeSplitParents_RemovesFlaggedParentsWithoutLoadedChildren()
    {
        var capitec = BudgetTransactionQueryProcessor
            .ExcludeSplitParents(
            [
                CreateCapitecTransaction(1, 100m) with { IsSplitParent = true },
                CreateCapitecTransaction(2, 50m)
            ])
            .ToList();
        var discovery = BudgetTransactionQueryProcessor
            .ExcludeSplitParents(
            [
                CreateDiscoveryTransaction(1, 100m) with { IsSplitParent = true },
                CreateDiscoveryTransaction(2, 50m)
            ])
            .ToList();

        Assert.Multiple(() =>
        {
            Assert.That(capitec.Select(transaction => transaction.Id), Is.EqualTo(new[] { 2 }));
            Assert.That(discovery.Select(transaction => transaction.Id), Is.EqualTo(new[] { 2 }));
        });
    }

    [Test]
    public void ExcludeSplitParents_WithOrphanedChildren_KeepsChildren()
    {
        var capitecChild = CreateCapitecTransaction(2, 50m) with { ParentTransactionId = 999 };
        var discoveryChild = CreateDiscoveryTransaction(2, 50m) with { ParentTransactionId = 999 };

        var capitec = BudgetTransactionQueryProcessor.ExcludeSplitParents([capitecChild]);
        var discovery = BudgetTransactionQueryProcessor.ExcludeSplitParents([discoveryChild]);

        Assert.Multiple(() =>
        {
            Assert.That(capitec, Is.EqualTo(new[] { capitecChild }));
            Assert.That(discovery, Is.EqualTo(new[] { discoveryChild }));
        });
    }

    [Test]
    public void ExcludeSplitParents_WithEmptyCollections_ReturnsEmptyCollections()
    {
        Assert.Multiple(() =>
        {
            Assert.That(
                BudgetTransactionQueryProcessor.ExcludeSplitParents(Array.Empty<CapitecBankTransaction>()),
                Is.Empty);
            Assert.That(
                BudgetTransactionQueryProcessor.ExcludeSplitParents(Array.Empty<DiscoveryBankTransaction>()),
                Is.Empty);
        });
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
