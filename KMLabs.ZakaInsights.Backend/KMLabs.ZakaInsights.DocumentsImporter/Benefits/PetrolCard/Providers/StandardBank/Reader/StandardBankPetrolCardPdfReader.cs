using System.Text.RegularExpressions;
using KMLabs.ZakaInsights.DocumentsImporter.Benefits.PetrolCard.Providers.StandardBank.Models;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;

namespace KMLabs.ZakaInsights.DocumentsImporter.Benefits.PetrolCard.Providers.StandardBank.Reader;

/// <summary>
/// Reads Standard Bank Fleet Management transaction rows using the provider's fixed PDF columns.
/// </summary>
internal sealed partial class StandardBankPetrolCardPdfReader : IStandardBankPetrolCardPdfReader
{
    /// <inheritdoc />
    public StandardBankPetrolCardPdfExtract Read(Stream stream)
    {
        using var document = PdfDocument.Open(stream);
        var extract = new StandardBankPetrolCardPdfExtract();

        foreach (var page in document.GetPages())
        {
            var rows = BuildRows(page);
            extract.Lines.AddRange(rows.Select(JoinWords));
            extract.Transactions.AddRange(ReadTransactions(rows));
        }

        return extract;
    }

    private static List<List<Word>> BuildRows(Page page)
    {
        return page.GetWords()
            .GroupBy(word => Math.Round(word.BoundingBox.Bottom / 2, MidpointRounding.AwayFromZero) * 2)
            .OrderByDescending(group => group.Key)
            .Select(group => group.OrderBy(word => word.BoundingBox.Left).ToList())
            .ToList();
    }

    private static IEnumerable<StandardBankPetrolCardPdfTransactionRow> ReadTransactions(
        IReadOnlyList<List<Word>> rows)
    {
        var headerIndex = FindTransactionHeaderIndex(rows);
        if (headerIndex < 0)
        {
            yield break;
        }

        var columns = TransactionColumns.Create(rows[headerIndex]);

        foreach (var row in rows.Skip(headerIndex + 1))
        {
            var text = JoinWords(row);
            if (text.Contains("Totals:", StringComparison.OrdinalIgnoreCase) ||
                text.StartsWith("Purchases Summary", StringComparison.OrdinalIgnoreCase))
            {
                yield break;
            }

            var date = TextInRange(row, columns.Date, columns.Time);
            if (date == null || !TransactionDateRegex().IsMatch(date))
            {
                continue;
            }

            yield return new StandardBankPetrolCardPdfTransactionRow
            {
                Date = date,
                Time = TextInRange(row, columns.Time, columns.Category),
                Description = TextInRange(row, columns.Description, columns.Merchant) ?? string.Empty,
                Merchant = TextInRange(row, columns.Merchant, columns.Town),
                Town = TextInRange(row, columns.Town, columns.OilCompany),
                OilCompany = TextInRange(row, columns.OilCompany, columns.Odometer),
                Odometer = TextInRange(row, columns.Odometer, columns.Distance),
                DistanceKilometres = TextInRange(row, columns.Distance, columns.Litres),
                Litres = TextInRange(row, columns.Litres, columns.Total),
                TotalAmount = TextInRange(row, columns.Total, columns.VatInclusive) ?? string.Empty,
                VatInclusiveAmount = TextInRange(row, columns.VatInclusive, columns.Interest),
                InterestAmount = TextInRange(row, columns.Interest, columns.CostPerLitre),
                CostPerLitre = TextInRange(row, columns.CostPerLitre, columns.LitresPer100Kilometres),
                LitresPer100Kilometres = TextInRange(row, columns.LitresPer100Kilometres, columns.KilometresPerLitre),
                KilometresPerLitre = TextInRange(row, columns.KilometresPerLitre, columns.Warnings)
            };
        }
    }

    private static int FindTransactionHeaderIndex(IReadOnlyList<List<Word>> rows)
    {
        for (var index = 0; index < rows.Count; index++)
        {
            var row = rows[index];
            if (ContainsWord(row, "Date") &&
                ContainsWord(row, "Time") &&
                ContainsWord(row, "Description") &&
                ContainsWord(row, "Merchant") &&
                ContainsWord(row, "Litres") &&
                ContainsWord(row, "Total") &&
                ContainsWord(row, "Warnings"))
            {
                return index;
            }
        }

        return -1;
    }

    private static bool ContainsWord(IEnumerable<Word> words, string value)
    {
        return words.Any(word => word.Text.Equals(value, StringComparison.OrdinalIgnoreCase));
    }

    private static string JoinWords(IEnumerable<Word> words)
    {
        return string.Join(" ", words.OrderBy(word => word.BoundingBox.Left).Select(word => word.Text)).Trim();
    }

    private static string? TextInRange(IEnumerable<Word> words, double from, double to)
    {
        var value = string.Join(
                " ",
                words
                    .Where(word => word.BoundingBox.Left >= from && word.BoundingBox.Left < to)
                    .OrderBy(word => word.BoundingBox.Left)
                    .Select(word => word.Text))
            .Trim();

        return string.IsNullOrWhiteSpace(value) ? null : value;
    }

    [GeneratedRegex(@"^\d{4}/\d{2}/\d{2}$", RegexOptions.CultureInvariant)]
    private static partial Regex TransactionDateRegex();

    private sealed class TransactionColumns
    {
        public double Date { get; private init; }
        public double Time { get; private init; }
        public double Category { get; private init; }
        public double Description { get; private init; }
        public double Merchant { get; private init; }
        public double Town { get; private init; }
        public double OilCompany { get; private init; }
        public double Odometer { get; private init; }
        public double Distance { get; private init; }
        public double Litres { get; private init; }
        public double Total { get; private init; }
        public double VatInclusive { get; private init; }
        public double Interest { get; private init; }
        public double CostPerLitre { get; private init; }
        public double LitresPer100Kilometres { get; private init; }
        public double KilometresPerLitre { get; private init; }
        public double Warnings { get; private init; }

        public static TransactionColumns Create(IReadOnlyCollection<Word> header)
        {
            return new TransactionColumns
            {
                Date = GetColumnLeft(header, "Date"),
                Time = GetColumnLeft(header, "Time"),
                Category = GetColumnLeft(header, "Cat"),
                Description = GetColumnLeft(header, "Description"),
                Merchant = GetColumnLeft(header, "Merchant"),
                Town = GetColumnLeft(header, "Town"),
                OilCompany = GetColumnLeft(header, "Oil"),
                Odometer = GetColumnLeft(header, "Odo"),
                Distance = GetColumnLeft(header, "Span"),
                Litres = GetColumnLeft(header, "Litres"),
                Total = GetColumnLeft(header, "Total"),
                VatInclusive = GetColumnLeft(header, "VAT-Incl"),
                Interest = GetColumnLeft(header, "Interest"),
                CostPerLitre = GetColumnLeft(header, "Cost/Lt"),
                LitresPer100Kilometres = GetColumnLeft(header, "L/100"),
                KilometresPerLitre = GetColumnLeft(header, "KM/Ltr"),
                Warnings = GetColumnLeft(header, "Warnings")
            };
        }

        private static double GetColumnLeft(IEnumerable<Word> header, string name)
        {
            return header.Single(word => word.Text.Equals(name, StringComparison.OrdinalIgnoreCase)).BoundingBox.Left;
        }
    }
}
