using System.Text.RegularExpressions;
using KMLabs.ZakaInsights.DocumentsImporter.Statements.Banks.Discovery.Models.Pdf.Models;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;

namespace KMLabs.ZakaInsights.DocumentsImporter.Statements.Banks.Discovery.Reader
{
    /// <summary>Reads Discovery statement columns by their positions in the document.</summary>
    public class DiscoveryPdfReader : IDiscoveryPdfReader
    {
        private static readonly Regex DateRegex = new(@"^\d{1,2} \w{3,9} \d{4}\b", RegexOptions.Compiled);
        private static readonly Regex AmountRegex = new(@"-?\s*R\s*\d[\d,\s]*\.\d{2}", RegexOptions.Compiled);

        /// <inheritdoc />
        public DiscoveryPdfExtract Read(Stream stream)
        {
            using var document = PdfDocument.Open(stream);
            var extract = new DiscoveryPdfExtract();

            foreach (var page in document.GetPages())
            {
                var lines = page.GetWords()
                    .GroupBy(word => Math.Round(word.BoundingBox.Bottom / 2, MidpointRounding.AwayFromZero) * 2)
                    .OrderByDescending(group => group.Key)
                    .Select(group => group.OrderBy(word => word.BoundingBox.Left).ToList())
                    .ToList();

                extract.Lines.AddRange(lines.Select(JoinWords));
                extract.Transactions.AddRange(ReadTransactions(lines));
            }

            return extract;
        }

        private static IEnumerable<DiscoveryPdfTransactionRow> ReadTransactions(List<List<Word>> lines)
        {
            var headerIndex = lines.FindIndex(line =>
                line.FirstOrDefault()?.Text == "Date" &&
                line.Any(word => word.Text == "Type") &&
                line.Any(word => word.Text == "Details") &&
                line.Any(word => word.Text == "Amount"));
            if (headerIndex < 0)
            {
                yield break;
            }

            var header = lines[headerIndex];
            var typeLeft = header.First(word => word.Text == "Type").BoundingBox.Left - 2;
            var detailsLeft = header.First(word => word.Text == "Details").BoundingBox.Left - 2;
            var cardLeft = header.FirstOrDefault(word => word.Text == "Card")?.BoundingBox.Left - 2 ?? typeLeft;
            var balanceLeft = header.FirstOrDefault(word => word.Text == "Balance")?.BoundingBox.Left - 2 ?? double.MaxValue;
            var table = lines.Skip(headerIndex + 1)
                .TakeWhile(line => !IsTableEnd(JoinWords(line)))
                .Where(line => !JoinWords(line).StartsWith("Opening balance", StringComparison.OrdinalIgnoreCase) &&
                    JoinWords(line) != "Straight Budget")
                .ToList();
            var anchors = table.Where(line => DateRegex.IsMatch(JoinWords(line.Where(word => word.BoundingBox.Left < cardLeft))))
                .ToList();

            for (var index = 0; index < anchors.Count; index++)
            {
                var anchor = anchors[index];
                var baseline = anchor[0].BoundingBox.Bottom;
                var top = index == 0 ? double.MaxValue : (anchors[index - 1][0].BoundingBox.Bottom + baseline) / 2;
                var bottom = index == anchors.Count - 1 ? double.MinValue : (anchors[index + 1][0].BoundingBox.Bottom + baseline) / 2;
                var words = table.Where(line => line[0].BoundingBox.Bottom <= top && line[0].BoundingBox.Bottom > bottom)
                    .SelectMany(line => line)
                    .ToList();
                var amountCandidates = anchor.Where(word => word.BoundingBox.Left >= detailsLeft && word.BoundingBox.Left < balanceLeft)
                    .ToList();
                var amountText = JoinWords(amountCandidates);
                var matches = AmountRegex.Matches(amountText);
                if (matches.Count == 0)
                {
                    throw new FormatException("A Discovery transaction row is missing its amount.");
                }

                var match = matches[^1];
                var amountWords = new HashSet<Word>();
                var offset = 0;
                foreach (var word in amountCandidates)
                {
                    if (offset + word.Text.Length > match.Index && offset < match.Index + match.Length)
                    {
                        amountWords.Add(word);
                    }

                    offset += word.Text.Length + 1;
                }

                yield return new DiscoveryPdfTransactionRow(
                    JoinWords(words.Where(word => word.BoundingBox.Left < cardLeft)),
                    JoinWords(words.Where(word => word.BoundingBox.Left >= cardLeft && word.BoundingBox.Left < typeLeft)),
                    JoinWords(words.Where(word => word.BoundingBox.Left >= typeLeft && word.BoundingBox.Left < detailsLeft)),
                    JoinWords(words.Where(word => word.BoundingBox.Left >= detailsLeft && word.BoundingBox.Left < balanceLeft &&
                        !amountWords.Contains(word) && word.Text != "!!")),
                    match.Value.Trim());
            }
        }

        private static bool IsTableEnd(string line)
        {
            return line.StartsWith("Closing balance", StringComparison.OrdinalIgnoreCase)
                || line.StartsWith("Total VAT", StringComparison.OrdinalIgnoreCase)
                || line.StartsWith("Total credits", StringComparison.OrdinalIgnoreCase)
                || line.StartsWith("Total debits", StringComparison.OrdinalIgnoreCase)
                || line.StartsWith("Important information", StringComparison.OrdinalIgnoreCase)
                || line.StartsWith("***", StringComparison.OrdinalIgnoreCase)
                || line.StartsWith("!! =", StringComparison.OrdinalIgnoreCase)
                || line.StartsWith("Your interest rate", StringComparison.OrdinalIgnoreCase)
                || line.StartsWith("To qualify", StringComparison.OrdinalIgnoreCase)
                || line.StartsWith("1 Discovery Place", StringComparison.OrdinalIgnoreCase)
                || line.StartsWith("Discovery Bank Limited", StringComparison.OrdinalIgnoreCase)
                || line.StartsWith("FSP number", StringComparison.OrdinalIgnoreCase);
        }

        private static string JoinWords(IEnumerable<Word> words)
        {
            return string.Join(" ", words.Select(word => word.Text)).Trim();
        }
    }
}
