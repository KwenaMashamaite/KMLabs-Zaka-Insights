using KMLabs.ZakaInsights.Application.Providers;

namespace KMLabs.ZakaInsights.Application.Tests.Matchers;

public sealed class CapitecInternalTransferMatcherTests
{
    private static readonly DateTime TransactionDate = new(2026, 7, 15);

    [Test]
    public void FindMatchedIndexes_WithValidPair_MatchesBothCandidateIndexes()
    {
        var result = CapitecInternalTransferMatcher.FindMatchedIndexes(
        [
            Candidate(
                10,
                "1001",
                "  BANKING APP TRANSFER TO Savings Account : TRANSFER Monthly  ",
                250m,
                false),
            Candidate(
                20,
                "2002",
                "banking app transfer received from main account: transfer monthly",
                250m,
                true)
        ]);

        Assert.That(result, Is.EquivalentTo(new[] { 10, 20 }));
    }

    [Test]
    public void FindMatchedIndexes_WithMissingOptionalReferences_MatchesPair()
    {
        var result = CapitecInternalTransferMatcher.FindMatchedIndexes(
        [
            Candidate(0, "1001", "Banking app transfer to account: transfer", 50m, false),
            Candidate(1, "2002", "Banking app transfer received from account: transfer", 50m, true)
        ]);

        Assert.That(result, Is.EquivalentTo(new[] { 0, 1 }));
    }

    [TestCase("1001", 250, 0, "monthly", true)]
    [TestCase("2002", 249, 0, "monthly", true)]
    [TestCase("2002", 250, 1, "monthly", true)]
    [TestCase("2002", 250, 0, "different", true)]
    [TestCase("2002", 250, 0, "monthly", false)]
    public void FindMatchedIndexes_WithInvalidIncomingCandidate_ReturnsNoMatches(
        string accountNumber,
        decimal amount,
        int dayOffset,
        string reference,
        bool isMoneyIn)
    {
        var result = CapitecInternalTransferMatcher.FindMatchedIndexes(
        [
            Candidate(
                0,
                "1001",
                "Banking app transfer to savings account: transfer monthly",
                250m,
                false),
            Candidate(
                1,
                accountNumber,
                $"Banking app transfer received from main account: transfer {reference}",
                amount,
                isMoneyIn,
                dayOffset)
        ]);

        Assert.That(result, Is.Empty);
    }

    [Test]
    public void FindMatchedIndexes_WithMalformedDescriptions_ReturnsNoMatches()
    {
        var result = CapitecInternalTransferMatcher.FindMatchedIndexes(
        [
            Candidate(0, "1001", "Ordinary payment", 100m, false),
            Candidate(1, "2002", "Ordinary deposit", 100m, true)
        ]);

        Assert.That(result, Is.Empty);
    }

    [Test]
    public void FindMatchedIndexes_WithTwoOutgoingCandidates_UsesIncomingCandidateOnlyOnce()
    {
        var result = CapitecInternalTransferMatcher.FindMatchedIndexes(
        [
            Candidate(10, "1001", "Banking app transfer to account: transfer", 100m, false),
            Candidate(11, "1002", "Banking app transfer to account: transfer", 100m, false),
            Candidate(12, "2002", "Banking app transfer received from account: transfer", 100m, true)
        ]);

        Assert.Multiple(() =>
        {
            Assert.That(result, Has.Count.EqualTo(2));
            Assert.That(result, Does.Contain(12));
            Assert.That(result.Count(index => index is 10 or 11), Is.EqualTo(1));
        });
    }

    [Test]
    public void FindMatchedIndexes_WithNoCandidates_ReturnsEmptySet()
    {
        var result = CapitecInternalTransferMatcher.FindMatchedIndexes([]);

        Assert.That(result, Is.Empty);
    }

    private static CapitecInternalTransferCandidate Candidate(
        int index,
        string accountNumber,
        string description,
        decimal amount,
        bool isMoneyIn,
        int dayOffset = 0) =>
        new(index, accountNumber, TransactionDate.AddDays(dayOffset), description, amount, isMoneyIn);
}
