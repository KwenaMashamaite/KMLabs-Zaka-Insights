using KMLabs.ZakaInsights.DocumentsImporter.Statements.Banks.Discovery.Models.Pdf.Models;
using KMLabs.ZakaInsights.DocumentsImporter.Statements.Banks.Discovery.Parser;

namespace KMLabs.ZakaInsights.Application.Tests.Providers;

public sealed class DiscoveryPdfParserTests
{
    [TestCase("Provider category / 2026", "Original description", "Provider category / 2026", "Original description", false)]
    [TestCase("Debit order", "Payment", "Debit Order", "Payment", false)]
    [TestCase("RPP", "PayShap Rent", "RPP PayShap", "Rent", false)]
    [TestCase("RPP", "PayShap Rent", "RPP", "PayShap Rent", true)]
    [TestCase("RPP", "PayShapOther", "RPP", "PayShapOther", false)]
    [TestCase("", "No category supplied", "", "No category supplied", false)]
    public void Parse_ProviderCategories_PreservesExistingContract(
        string type, string details, string expectedType, string expectedDetails, bool savings)
    {
        var extract = CreateExtract(savings);
        extract.Transactions.Add(new DiscoveryPdfTransactionRow("5 Sept 2026", null, type, details, "R1 234.56"));
        var statement = new DiscoveryPdfParser().Parse(extract);
        var transaction = statement.Transactions.Single();
        Assert.Multiple(() =>
        {
            Assert.That(transaction.Type, Is.EqualTo(expectedType));
            Assert.That(transaction.Details, Is.EqualTo(expectedDetails));
            Assert.That(transaction.Date, Is.EqualTo(new DateTime(2026, 9, 5)));
            Assert.That(transaction.CardNumberMasked, Is.Null);
            Assert.That(transaction.Amount, Is.EqualTo(1234.56m));
            Assert.That(transaction.IsCredit, Is.True);
            Assert.That(statement.PeriodFrom, Is.EqualTo(new DateTime(2026, 9, 1)));
            Assert.That(statement.PeriodTo, Is.EqualTo(new DateTime(2026, 9, 30)));
        });
    }

    [TestCase("5 Sep 2026", "not an amount")]
    [TestCase("32 Sep 2026", "R1.00")]
    public void Parse_InvalidFinancialCells_ThrowsFormatException(string date, string amount)
    {
        var extract = CreateExtract(false);
        extract.Transactions.Add(new DiscoveryPdfTransactionRow(date, null, "Any category", "Description", amount));
        Assert.That(() => new DiscoveryPdfParser().Parse(extract), Throws.TypeOf<FormatException>());
    }

    [Test]
    public void Parse_ZeroAmountAndWrappedText_NormalizesWhitespaceWithoutChangingCategory()
    {
        var extract = CreateExtract(false);
        extract.Transactions.Add(new DiscoveryPdfTransactionRow("5 Sep 2026", "", "New\ncategory", "Some\n details", "R0.00"));
        var transaction = new DiscoveryPdfParser().Parse(extract).Transactions.Single();
        Assert.Multiple(() =>
        {
            Assert.That(transaction.Type, Is.EqualTo("New category"));
            Assert.That(transaction.Details, Is.EqualTo("Some details"));
            Assert.That(transaction.Amount, Is.Zero);
            Assert.That(transaction.IsCredit, Is.False);
            Assert.That(transaction.CardNumberMasked, Is.Null);
        });
    }

    private static DiscoveryPdfExtract CreateExtract(bool savings)
    {
        var extract = new DiscoveryPdfExtract();
        extract.Lines.AddRange(new[]
        {
            savings ? "Discovery Savings Account statement" : "Discovery Gold statement",
            "Discovery Gold 12345678901",
            "Statement date 30 September 2026",
            "Statement period 1 Sep 2026 - 30 Sep 2026",
            "Opening balance R0.00",
            "Closing balance R1 234.56"
        });
        return extract;
    }
}
