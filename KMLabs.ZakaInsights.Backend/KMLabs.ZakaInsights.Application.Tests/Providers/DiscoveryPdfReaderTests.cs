using KMLabs.ZakaInsights.DocumentsImporter.Statements.Banks.Discovery.Reader;
using KMLabs.ZakaInsights.DocumentsImporter.Statements.Banks.Discovery.Parser;
using UglyToad.PdfPig.Writer;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Fonts.Standard14Fonts;

namespace KMLabs.ZakaInsights.Application.Tests.Providers;

public sealed class DiscoveryPdfReaderTests
{
    [TestCase("New Provider Category", false)]
    [TestCase("POS Purchase", false)]
    [TestCase("", false)]
    [TestCase("New Provider Category", true)]
    public void Read_DocumentCategory_PreservesCellsAndAmounts(string category, bool savings)
    {
        using var stream = CreatePdf(category, savings);
        var extract = new DiscoveryPdfReader().Read(stream);
        var statement = new DiscoveryPdfParser().Parse(extract);
        var transaction = statement.Transactions.Single();
        Assert.Multiple(() =>
        {
            Assert.That(transaction.Type, Is.EqualTo(category));
            Assert.That(transaction.Details, Is.EqualTo("Purchase description R12.00 continued details"));
            Assert.That(transaction.Date, Is.EqualTo(new DateTime(2026, 9, 5)));
            Assert.That(transaction.CardNumberMasked, Is.EqualTo(savings ? null : "***1234"));
            Assert.That(transaction.Amount, Is.EqualTo(123.45m));
            Assert.That(transaction.IsCredit, Is.False);
            Assert.That(statement.AccountNumber, Is.EqualTo("12345678901"));
            Assert.That(statement.OpeningBalance, Is.EqualTo(200m));
            Assert.That(statement.ClosingBalance, Is.EqualTo(76.55m));
            Assert.That(statement.IsSavingsAccount, Is.EqualTo(savings));
        });
    }

    [Test]
    public void Read_NoTransactionTable_ReturnsMetadataWithoutTransactions()
    {
        var builder = new PdfDocumentBuilder();
        var font = builder.AddStandard14Font(Standard14Font.Helvetica);
        builder.AddPage(595, 842).AddText("Discovery statement", 9, new PdfPoint(40, 750), font);
        using var stream = new MemoryStream(builder.Build());
        var extract = new DiscoveryPdfReader().Read(stream);
        Assert.Multiple(() =>
        {
            Assert.That(extract.Lines, Is.EqualTo(new[] { "Discovery statement" }));
            Assert.That(extract.Transactions, Is.Empty);
        });
    }

    [Test]
    public void Read_MissingAmount_RejectsRow()
    {
        using var stream = CreatePdf("New category", false, false);
        Assert.That(() => new DiscoveryPdfReader().Read(stream),
            Throws.TypeOf<FormatException>().With.Message.EqualTo("A Discovery transaction row is missing its amount."));
    }

    [Test]
    public void Read_AdjacentWrappedRows_KeepsCategoriesAndDescriptionsWithTheirDates()
    {
        using var stream = CreatePdf("New category", false, multipleRows: true);
        var rows = new DiscoveryPdfReader().Read(stream).Transactions;
        Assert.Multiple(() =>
        {
            Assert.That(rows.Select(row => row.Date), Is.EqualTo(new[] { "5 Sept 2026", "6 Sept 2026" }));
            Assert.That(rows.Select(row => row.Type), Is.EqualTo(new[] { "New category", "Another category" }));
            Assert.That(rows.Select(row => row.Details), Is.EqualTo(new[]
            {
                "Purchase description R12.00 continued details", "Next description second line"
            }));
            Assert.That(rows.Select(row => row.Amount), Is.EqualTo(new[] { "- R123.45", "R10.00" }));
            Assert.That(rows.Select(row => row.CardNumberMasked), Is.EqualTo(new[] { "***1234", "" }));
        });
    }

    private static MemoryStream CreatePdf(string category, bool savings, bool includeAmount = true, bool multipleRows = false)
    {
        var builder = new PdfDocumentBuilder();
        var font = builder.AddStandard14Font(Standard14Font.Helvetica);
        var page = builder.AddPage(595, 842);
        void Text(string text, double x, double y)
        {
            if (text.Length > 0)
            {
                page.AddText(text, 8, new PdfPoint(x, y), font);
            }
        }

        Text(savings ? "Discovery Savings Account statement" : "Discovery Gold statement", 40, 790);
        Text("Discovery Gold 12345678901", 40, 770);
        Text("Statement date 30 September 2026", 40, 750);
        Text("Statement period 1 Sept 2026 - 30 Sept 2026", 40, 730);
        Text("Opening balance R200.00", 40, 710);
        Text("Closing balance R76.55", 40, 690);
        Text("Date", 40, 650);
        if (!savings)
        {
            Text("Card no.", 100, 650);
            Text("***1234", 100, 600);
        }

        Text("Type", 160, 650);
        Text("Details", 265, 650);
        Text("Amount", 460, 650);
        if (savings)
        {
            Text("Balance", 530, 650);
            Text("R76.55", 530, 600);
        }

        Text("5 Sept 2026", 40, 600);
        var split = category.LastIndexOf(' ');
        Text(split > 0 ? category[..split] : category, 160, 605);
        Text(split > 0 ? category[(split + 1)..] : "", 160, 595);
        Text(includeAmount ? "Purchase description R12.00" : "Purchase description", 265, 605);
        Text("continued details", 265, 595);
        if (includeAmount)
        {
            Text("- R123.45", 460, 600);
        }

        if (multipleRows)
        {
            Text("6 Sept 2026", 40, 570);
            Text("Another", 160, 575);
            Text("category", 160, 565);
            Text("Next description", 265, 575);
            Text("second line", 265, 565);
            Text("R10.00", 460, 570);
        }

        Text("Closing balance R76.55", 265, 540);
        return new MemoryStream(builder.Build());
    }
}
