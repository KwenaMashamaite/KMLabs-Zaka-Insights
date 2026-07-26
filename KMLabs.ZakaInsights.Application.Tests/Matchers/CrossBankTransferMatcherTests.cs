using KMLabs.ZakaInsights.Application.Providers;
using KMLabs.ZakaInsights.DTOs.Financial;

namespace KMLabs.ZakaInsights.Application.Tests.Matchers;

public sealed class CrossBankTransferMatcherTests
{
    private static readonly DateTime OutgoingDate = new(2026, 7, 10);

    [TestCase("capitec", "discovery", "Banking app external payment: Discovery Bank Acc", 0)]
    [TestCase("Capitec Bank", "Discovery Bank", " BANKING APP EXTERNAL PAYSHAP PAYMENT : DISCOVERY BANK ACC ", 7)]
    public void FindMatchedIndexes_WithRecognizedPair_MatchesBothIndexes(
        string outgoingProvider,
        string incomingProvider,
        string description,
        int settlementDays)
    {
        var outgoing = Transaction(outgoingProvider, 10, OutgoingDate, description, moneyOut: 500m);
        var incoming = Transaction(
            incomingProvider,
            20,
            OutgoingDate.AddDays(settlementDays),
            "Incoming transfer",
            moneyIn: 500m);

        var result = CrossBankTransferMatcher.FindMatchedIndexes([outgoing, incoming]);

        Assert.That(result, Is.EquivalentTo(new[] { 0, 1 }));
    }

    [TestCase(499, 2, "discovery", "Banking app external payment: Discovery Bank Acc")]
    [TestCase(500, -1, "discovery", "Banking app external payment: Discovery Bank Acc")]
    [TestCase(500, 8, "discovery", "Banking app external payment: Discovery Bank Acc")]
    [TestCase(500, 2, "capitec", "Banking app external payment: Discovery Bank Acc")]
    [TestCase(500, 2, "discovery", "Ordinary external payment")]
    public void FindMatchedIndexes_WithInvalidCandidate_ReturnsNoMatches(
        decimal incomingAmount,
        int settlementDays,
        string incomingProvider,
        string outgoingDescription)
    {
        var result = CrossBankTransferMatcher.FindMatchedIndexes(
        [
            Transaction("capitec", 1, OutgoingDate, outgoingDescription, moneyOut: 500m),
            Transaction(
                incomingProvider,
                2,
                OutgoingDate.AddDays(settlementDays),
                "Incoming transfer",
                moneyIn: incomingAmount)
        ]);

        Assert.That(result, Is.Empty);
    }

    [Test]
    public void FindMatchedIndexes_WithTwoOutgoingTransfers_UsesIncomingTransferOnlyOnce()
    {
        var description = "Banking app external payment: Discovery Bank Acc";
        var result = CrossBankTransferMatcher.FindMatchedIndexes(
        [
            Transaction("capitec", 1, OutgoingDate, description, moneyOut: 500m),
            Transaction("capitec", 2, OutgoingDate, description, moneyOut: 500m),
            Transaction("discovery", 3, OutgoingDate.AddDays(1), "Incoming", moneyIn: 500m)
        ]);

        Assert.Multiple(() =>
        {
            Assert.That(result, Has.Count.EqualTo(2));
            Assert.That(result, Does.Contain(2));
            Assert.That(result.Count(index => index is 0 or 1), Is.EqualTo(1));
        });
    }

    [Test]
    public void FindMatchedIndexes_WithZeroAmounts_ReturnsNoMatches()
    {
        var result = CrossBankTransferMatcher.FindMatchedIndexes(
        [
            Transaction(
                "capitec",
                1,
                OutgoingDate,
                "Banking app external payment: Discovery Bank Acc",
                moneyOut: 0m),
            Transaction("discovery", 2, OutgoingDate, "Incoming", moneyIn: 0m)
        ]);

        Assert.That(result, Is.Empty);
    }

    [Test]
    public void FindMatchedIndexes_WithNoTransactions_ReturnsEmptySet()
    {
        var result = CrossBankTransferMatcher.FindMatchedIndexes([]);

        Assert.That(result, Is.Empty);
    }

    private static ZInTransaction Transaction(
        string provider,
        int id,
        DateTime date,
        string description,
        decimal? moneyIn = null,
        decimal? moneyOut = null) =>
        new(
            provider,
            id,
            id.ToString(),
            date,
            description,
            description,
            null,
            "Transfer",
            "Transfer",
            null,
            moneyIn,
            moneyOut,
            null,
            null,
            null,
            null);
}
