using KMLabs.ZakaInsights.Application.Services;
using KMLabs.ZakaInsights.DTOs.Financial;

namespace KMLabs.ZakaInsights.Application.Tests.Validation;

public sealed class TransactionSplitValidatorTests
{
    [Test]
    public void Validate_RequiresAtLeastTwoChildren()
    {
        var exception = Assert.Throws<InvalidOperationException>(() =>
            TransactionSplitValidator.Validate(100m,
            [
                new SaveZInTransactionSplitChildRequest("Groceries", 100m, "Food")
            ]));

        Assert.That(exception!.Message, Does.Contain("at least two"));
    }

    [Test]
    public void Validate_RequiresExactParentTotal()
    {
        var exception = Assert.Throws<InvalidOperationException>(() =>
            TransactionSplitValidator.Validate(100m,
            [
                new SaveZInTransactionSplitChildRequest("Groceries", 40m, "Food"),
                new SaveZInTransactionSplitChildRequest("Household", 59.99m, "Home")
            ]));

        Assert.That(exception!.Message, Does.Contain("exactly equal"));
    }

    [TestCase(0)]
    [TestCase(-1)]
    [TestCase(10.001)]
    public void Validate_RejectsInvalidChildAmounts(decimal amount)
    {
        Assert.Throws<InvalidOperationException>(() =>
            TransactionSplitValidator.Validate(20m,
            [
                new SaveZInTransactionSplitChildRequest("First", amount, "Food"),
                new SaveZInTransactionSplitChildRequest("Second", 20m - amount, "Home")
            ]));
    }

    [Test]
    public void EnsureCanSplit_RejectsNestedSplitting()
    {
        Assert.Throws<InvalidOperationException>(() => TransactionSplitValidator.EnsureCanSplit(42));
        Assert.DoesNotThrow(() => TransactionSplitValidator.EnsureCanSplit(null));
    }

    [Test]
    public void PreserveCapitecDirection_PreservesCreditAndDebitDirection()
    {
        Assert.That(
            TransactionSplitValidator.PreserveCapitecDirection(100m, null, 40m),
            Is.EqualTo((40m, (decimal?)null)));
        Assert.That(
            TransactionSplitValidator.PreserveCapitecDirection(null, -100m, 40m),
            Is.EqualTo(((decimal?)null, -40m)));
    }
}
