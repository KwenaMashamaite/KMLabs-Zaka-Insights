using KMLabs.ZakaInsights.Application.Providers;
using KMLabs.ZakaInsights.Domain.Financial;
using KMLabs.ZakaInsights.DTOs.Financial;

namespace KMLabs.ZakaInsights.Application.Tests.Matchers;

public sealed class UserTransferRuleMatcherTests
{
    private static readonly DateTime RuleCreatedAtUtc = new(2026, 10, 8, 8, 0, 0, DateTimeKind.Utc);

    [Test]
    public void FindMatchedIndexes_WithSameRuleAndDifferentPairAmounts_MatchesEveryQualifyingPair()
    {
        var rule = Rule(TransferRuleType.InterAccount);
        var transactions = new[]
        {
            Transaction(1, "discovery", "7230", new DateTime(2026, 9, 29), "Payment of overdue amount", "Transfer", moneyOut: 100m),
            Transaction(2, "discovery", "3806", new DateTime(2026, 9, 29), "Transfer from available balance", "Transfer", moneyIn: 100m),
            Transaction(3, "discovery", "7230", new DateTime(2026, 10, 2), "Payment of overdue amount", "Transfer", moneyOut: 275m),
            Transaction(4, "discovery", "3806", new DateTime(2026, 10, 2), "Transfer from available balance", "Transfer", moneyIn: 275m)
        };

        var result = UserTransferRuleMatcher.FindMatchedIndexes(transactions, [rule]);

        Assert.That(result, Is.EquivalentTo(new[] { 0, 1, 2, 3 }));
    }

    [Test]
    public void FindMatchedIndexes_WhenCategoryDoesNotMatch_DoesNotMatchPair()
    {
        var rule = Rule(TransferRuleType.InterAccount);
        var transactions = new[]
        {
            Transaction(1, "discovery", "7230", new DateTime(2026, 9, 29), "Payment of overdue amount", "Fees", moneyOut: 100m),
            Transaction(2, "discovery", "3806", new DateTime(2026, 9, 29), "Transfer from available balance", "Transfer", moneyIn: 100m)
        };

        var result = UserTransferRuleMatcher.FindMatchedIndexes(transactions, [rule]);

        Assert.That(result, Is.Empty);
    }

    [Test]
    public void FindMatchedIndexes_WithCrossBankRule_UsesStandardSettlementWindow()
    {
        var rule = Rule(
            TransferRuleType.CrossBank,
            sourceProvider: "capitec",
            destinationProvider: "discovery");
        var transactions = new[]
        {
            Transaction(1, "capitec", "7230", new DateTime(2026, 9, 20), "Payment of overdue amount", "Transfer", moneyOut: 600m),
            Transaction(2, "discovery", "3806", new DateTime(2026, 9, 27), "Transfer from available balance", "Transfer", moneyIn: 600m),
            Transaction(3, "capitec", "7230", new DateTime(2026, 9, 20), "Payment of overdue amount", "Transfer", moneyOut: 800m),
            Transaction(4, "discovery", "3806", new DateTime(2026, 9, 28), "Transfer from available balance", "Transfer", moneyIn: 800m)
        };

        var result = UserTransferRuleMatcher.FindMatchedIndexes(transactions, [rule]);

        Assert.That(result, Is.EquivalentTo(new[] { 0, 1 }));
    }

    [Test]
    public void FindMatchedIndexes_WithFutureOnlyRule_ExcludesTransactionsBeforeCreationDate()
    {
        var rule = Rule(
            TransferRuleType.InterAccount,
            applyToExisting: false,
            applyToFuture: true);
        var transactions = new[]
        {
            Transaction(1, "discovery", "7230", new DateTime(2026, 10, 7), "Payment of overdue amount", "Transfer", moneyOut: 100m),
            Transaction(2, "discovery", "3806", new DateTime(2026, 10, 7), "Transfer from available balance", "Transfer", moneyIn: 100m),
            Transaction(3, "discovery", "7230", new DateTime(2026, 10, 9), "Payment of overdue amount", "Transfer", moneyOut: 200m),
            Transaction(4, "discovery", "3806", new DateTime(2026, 10, 9), "Transfer from available balance", "Transfer", moneyIn: 200m)
        };

        var result = UserTransferRuleMatcher.FindMatchedIndexes(transactions, [rule]);

        Assert.That(result, Is.EquivalentTo(new[] { 2, 3 }));
    }

    private static ZInTransferRule Rule(
        TransferRuleType type,
        string sourceProvider = "discovery",
        string destinationProvider = "discovery",
        bool applyToExisting = true,
        bool applyToFuture = true)
    {
        return new ZInTransferRule(
            1,
            "Credit card repayment",
            type,
            sourceProvider,
            "7230",
            "Payment of overdue amount",
            "Transfer",
            destinationProvider,
            "3806",
            "Transfer from available balance",
            "Transfer",
            applyToExisting,
            applyToFuture,
            RuleCreatedAtUtc,
            RuleCreatedAtUtc);
    }

    private static ZInTransaction Transaction(
        int id,
        string provider,
        string accountNumber,
        DateTime date,
        string description,
        string category,
        decimal? moneyIn = null,
        decimal? moneyOut = null)
    {
        return new ZInTransaction(
            provider,
            id,
            accountNumber,
            date,
            description,
            description,
            null,
            category,
            category,
            null,
            moneyIn,
            moneyOut,
            null,
            null,
            null,
            null);
    }
}
