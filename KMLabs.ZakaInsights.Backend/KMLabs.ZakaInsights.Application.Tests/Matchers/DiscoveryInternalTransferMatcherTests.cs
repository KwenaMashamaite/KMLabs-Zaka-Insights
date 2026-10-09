using KMLabs.ZakaInsights.Application.Providers;

namespace KMLabs.ZakaInsights.Application.Tests.Matchers;

public sealed class DiscoveryInternalTransferMatcherTests
{
    private static readonly DateTime TransactionDate = new(2026, 7, 15);

    [Test]
    public void FindMatchedIndexes_WithValidInterAccountPair_MatchesBothIndexes()
    {
        var result = DiscoveryInternalTransferMatcher.FindMatchedIndexes(
        [
            Candidate(10, "0000-1234", " INTER ACCOUNT TRANSFER TO ACCOUNT 5678 ", 250m, false),
            Candidate(20, "0000-5678", "inter account transfer from account 1234", 250m, true)
        ]);

        Assert.That(result, Is.EquivalentTo(new[] { 10, 20 }));
    }

    [TestCase("0000-1234", 250, 0, "1234", true)]
    [TestCase("0000-5678", 249, 0, "1234", true)]
    [TestCase("0000-5678", 250, 1, "1234", true)]
    [TestCase("0000-5678", 250, 0, "9999", true)]
    [TestCase("0000-5678", 250, 0, "1234", false)]
    public void FindMatchedIndexes_WithInvalidInterAccountCandidate_ReturnsNoMatches(
        string accountNumber,
        decimal amount,
        int dayOffset,
        string referencedAccount,
        bool isMoneyIn)
    {
        var result = DiscoveryInternalTransferMatcher.FindMatchedIndexes(
        [
            Candidate(0, "0000-1234", "Inter account transfer to account 5678", 250m, false),
            Candidate(
                1,
                accountNumber,
                $"Inter account transfer from account {referencedAccount}",
                amount,
                isMoneyIn,
                dayOffset)
        ]);

        Assert.That(result, Is.Empty);
    }

    [Test]
    public void FindMatchedIndexes_WithValidDebitOrderPair_MatchesBothIndexes()
    {
        var result = DiscoveryInternalTransferMatcher.FindMatchedIndexes(
        [
            Candidate(1, "00001234", "DiscBank 5678", 90m, false, category: "Debit Order"),
            Candidate(2, "00005678", "DiscBank 1234", 90m, true, category: "debit order")
        ]);

        Assert.That(result, Is.EquivalentTo(new[] { 1, 2 }));
    }

    [Test]
    public void FindMatchedIndexes_WithDebitOrderDescriptionsWithoutReferences_MatchesPair()
    {
        var result = DiscoveryInternalTransferMatcher.FindMatchedIndexes(
        [
            Candidate(1, "00001234", "Monthly debit order", 90m, false, category: "Debit Order"),
            Candidate(2, "00005678", "Reversal", 90m, true, category: "Debit Order")
        ]);

        Assert.That(result, Is.EquivalentTo(new[] { 1, 2 }));
    }

    [TestCase("Purchase", 90, 0)]
    [TestCase("Debit Order", 91, 0)]
    [TestCase("Debit Order", 90, 1)]
    public void FindMatchedIndexes_WithInvalidDebitOrderPair_ReturnsNoMatches(
        string category,
        decimal incomingAmount,
        int dayOffset)
    {
        var result = DiscoveryInternalTransferMatcher.FindMatchedIndexes(
        [
            Candidate(1, "00001234", "DiscBank 5678", 90m, false, category: category),
            Candidate(
                2,
                "00005678",
                "DiscBank 1234",
                incomingAmount,
                true,
                dayOffset,
                category)
        ]);

        Assert.That(result, Is.Empty);
    }

    [Test]
    public void FindMatchedIndexes_WithValidInterestCashbackAdjustment_MatchesBothIndexes()
    {
        var result = DiscoveryInternalTransferMatcher.FindMatchedIndexes(
        [
            Candidate(
                1,
                "00001234",
                "7.25% dynamic interest cashback adjustment at",
                30m,
                false,
                category: "Reward"),
            Candidate(2, "00001234", "7.25%", 30m, true, category: "Adjustment")
        ]);

        Assert.That(result, Is.EquivalentTo(new[] { 1, 2 }));
    }

    [TestCase("7.00%", 30, 0, "00001234")]
    [TestCase("7.25%", 31, 0, "00001234")]
    [TestCase("7.25%", 30, 1, "00001234")]
    [TestCase("7.25%", 30, 0, "00005678")]
    public void FindMatchedIndexes_WithInvalidInterestCashbackAdjustment_ReturnsNoMatches(
        string incomingDescription,
        decimal incomingAmount,
        int dayOffset,
        string incomingAccount)
    {
        var result = DiscoveryInternalTransferMatcher.FindMatchedIndexes(
        [
            Candidate(
                1,
                "00001234",
                "7.25% dynamic interest cashback adjustment at",
                30m,
                false,
                category: "Reward"),
            Candidate(
                2,
                incomingAccount,
                incomingDescription,
                incomingAmount,
                true,
                dayOffset,
                "Adjustment")
        ]);

        Assert.That(result, Is.Empty);
    }

    [Test]
    public void FindMatchedIndexes_WithValidCreditCardOverduePayment_MatchesBothIndexes()
    {
        var result = DiscoveryInternalTransferMatcher.FindMatchedIndexes(
        [
            Candidate(
                1,
                "12190923806",
                "Payment of overdue amount",
                100m,
                true,
                category: "Re-direct"),
            Candidate(
                2,
                "11038572320",
                "Transfer from available balance to account...3806",
                100m,
                false,
                category: "Re-direct")
        ]);

        Assert.That(result, Is.EquivalentTo(new[] { 1, 2 }));
    }

    [TestCase("11038572320", "Transfer from available balance to account...9999", 100, 0, false)]
    [TestCase("12190923806", "Transfer from available balance to account...3806", 100, 0, false)]
    [TestCase("11038572320", "Transfer from available balance to account...3806", 101, 0, false)]
    [TestCase("11038572320", "Transfer from available balance to account...3806", 100, 1, false)]
    [TestCase("11038572320", "Transfer from available balance to account...3806", 100, 0, true)]
    public void FindMatchedIndexes_WithInvalidCreditCardOverduePayment_ReturnsNoMatches(
        string incomingAccount,
        string incomingDescription,
        decimal incomingAmount,
        int dayOffset,
        bool isMoneyIn)
    {
        var result = DiscoveryInternalTransferMatcher.FindMatchedIndexes(
        [
            Candidate(1, "12190923806", "Payment of overdue amount", 100m, true),
            Candidate(
                2,
                incomingAccount,
                incomingDescription,
                incomingAmount,
                isMoneyIn,
                dayOffset)
        ]);

        Assert.That(result, Is.Empty);
    }

    [Test]
    public void FindMatchedIndexes_WithTwoOutgoingCandidates_UsesIncomingCandidateOnlyOnce()
    {
        var result = DiscoveryInternalTransferMatcher.FindMatchedIndexes(
        [
            Candidate(10, "00001234", "Inter account transfer to account 5678", 100m, false),
            Candidate(11, "99991234", "Inter account transfer to account 5678", 100m, false),
            Candidate(12, "00005678", "Inter account transfer from account 1234", 100m, true)
        ]);

        Assert.Multiple(() =>
        {
            Assert.That(result, Has.Count.EqualTo(2));
            Assert.That(result, Does.Contain(12));
            Assert.That(result.Count(index => index is 10 or 11), Is.EqualTo(1));
        });
    }

    [Test]
    public void FindMatchedIndexes_WithMalformedAndShortAccountValues_ReturnsNoMatches()
    {
        var result = DiscoveryInternalTransferMatcher.FindMatchedIndexes(
        [
            Candidate(0, "12", "Inter account transfer to account 34", 100m, false),
            Candidate(1, "34", "Inter account transfer from account 12", 100m, true),
            Candidate(2, "00001234", "Ordinary transfer", 100m, false)
        ]);

        Assert.That(result, Is.Empty);
    }

    [Test]
    public void FindMatchedIndexes_WithNoCandidates_ReturnsEmptySet()
    {
        var result = DiscoveryInternalTransferMatcher.FindMatchedIndexes([]);

        Assert.That(result, Is.Empty);
    }

    private static DiscoveryInternalTransferCandidate Candidate(
        int index,
        string accountNumber,
        string description,
        decimal amount,
        bool isMoneyIn,
        int dayOffset = 0,
        string category = "") =>
        new(
            index,
            accountNumber,
            TransactionDate.AddDays(dayOffset),
            description,
            amount,
            isMoneyIn,
            category);
}
