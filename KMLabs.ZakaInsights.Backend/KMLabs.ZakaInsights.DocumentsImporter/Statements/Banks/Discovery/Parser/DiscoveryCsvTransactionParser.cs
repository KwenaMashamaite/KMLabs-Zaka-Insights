using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using KMLabs.ZakaInsights.DocumentsImporter.Statements.Banks.Discovery.Models.Csv;
using KMLabs.ZakaInsights.DocumentsImporter.Statements.Core.Exceptions;

namespace KMLabs.ZakaInsights.DocumentsImporter.Statements.Banks.Discovery.Parser
{
    internal sealed class DiscoveryCsvTransactionParser : IDiscoveryCsvTransactionParser
    {
        private static readonly string[] RequiredColumns =
        [
            "Value Date",
            "Type",
            "Description",
            "Amount"
        ];

        public async Task<DiscoveryCsvTransactionExtract> ParseAsync(
            Stream stream,
            string fileName,
            CancellationToken ct = default)
        {
            var fileInfo = ParseFileName(fileName);
            var transactions = await ParseTransactionsAsync(stream, ct);

            if (transactions.Count == 0)
            {
                throw new StatementImportValidationException("The Discovery transactions CSV does not contain any transactions.");
            }

            return new DiscoveryCsvTransactionExtract
            {
                AccountNumber = fileInfo.AccountNumber,
                FromDate = fileInfo.FromDate,
                ToDate = fileInfo.ToDate,
                Transactions = transactions
            };
        }

        private static async Task<IReadOnlyList<DiscoveryCsvTransaction>> ParseTransactionsAsync(
            Stream stream,
            CancellationToken ct)
        {
            using var reader = new StreamReader(stream, leaveOpen: true);
            var header = await reader.ReadLineAsync(ct);

            if (header == null)
            {
                return [];
            }

            var indexes = GetCsvIndexes(ParseCsvLine(header));
            var transactions = new List<DiscoveryCsvTransaction>();

            while (await reader.ReadLineAsync(ct) is { } line)
            {
                if (string.IsNullOrWhiteSpace(line))
                {
                    continue;
                }

                transactions.Add(ParseTransaction(ParseCsvLine(line), indexes));
            }

            return transactions;
        }

        private static DiscoveryCsvTransaction ParseTransaction(
            IReadOnlyList<string> values,
            IReadOnlyDictionary<string, int> indexes)
        {
            try
            {
                var amount = decimal.Parse(
                    GetCsvValue(values, indexes, "Amount"),
                    NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
                    CultureInfo.InvariantCulture);

                return new DiscoveryCsvTransaction
                {
                    Date = DateTime.ParseExact(
                        GetCsvValue(values, indexes, "Value Date"),
                        "yyyy-MM-dd",
                        CultureInfo.InvariantCulture,
                        DateTimeStyles.None),
                    Type = NormalizeStatementType(GetCsvValue(values, indexes, "Type")),
                    Details = GetRequiredCsvValue(values, indexes, "Description"),
                    Amount = Math.Abs(amount),
                    IsCredit = amount > 0m
                };
            }
            catch (StatementImportValidationException)
            {
                throw;
            }
            catch (Exception ex)
            {
                throw new StatementImportValidationException($"The Discovery transactions CSV contains an invalid transaction row. {ex.Message}");
            }
        }

        private static Dictionary<string, int> GetCsvIndexes(IReadOnlyList<string> columns)
        {
            var indexes = columns
                .Select((column, index) => new { Column = column.Trim(), Index = index })
                .ToDictionary(x => x.Column, x => x.Index, StringComparer.OrdinalIgnoreCase);

            foreach (var requiredColumn in RequiredColumns)
            {
                if (!indexes.ContainsKey(requiredColumn))
                {
                    throw new StatementImportValidationException($"Discovery transactions CSV is missing '{requiredColumn}'.");
                }
            }

            return indexes;
        }

        private static string NormalizeStatementType(string type)
        {
            return type.Trim() switch
            {
                var value when value.Equals("Card on file", StringComparison.OrdinalIgnoreCase) => "POS Purchase",
                var value when value.Equals("Pending", StringComparison.OrdinalIgnoreCase) => "POS Purchase",
                var value when value.Equals("PayShap payment", StringComparison.OrdinalIgnoreCase) => "RPP PayShap",
                var value when value.Equals("Debit order", StringComparison.OrdinalIgnoreCase) => "Debit Order",
                var value => value
            };
        }

        private static TransactionExtractFileName ParseFileName(string fileName)
        {
            var name = Path.GetFileName(fileName);
            var match = Regex.Match(
                name,
                @"^DiscoveryBank_(?<account>\d+)_(?<from>\d{8})_(?<to>\d{8})\.csv$",
                RegexOptions.IgnoreCase);

            if (!match.Success)
            {
                throw new StatementImportValidationException("The uploaded CSV does not match the expected official Discovery transactions format.");
            }

            return new TransactionExtractFileName(
                match.Groups["account"].Value,
                ParseFileNameDate(match.Groups["from"].Value),
                ParseFileNameDate(match.Groups["to"].Value));
        }

        private static DateTime ParseFileNameDate(string value)
        {
            return DateTime.ParseExact(
                value,
                "yyyyMMdd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None);
        }

        private static string GetRequiredCsvValue(
            IReadOnlyList<string> values,
            IReadOnlyDictionary<string, int> indexes,
            string column)
        {
            var value = GetCsvValue(values, indexes, column);
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new StatementImportValidationException($"Discovery transactions CSV has an empty '{column}' value.");
            }

            return value;
        }

        private static string GetCsvValue(
            IReadOnlyList<string> values,
            IReadOnlyDictionary<string, int> indexes,
            string column)
        {
            var index = indexes[column];
            return index < values.Count ? values[index].Trim() : string.Empty;
        }

        private static IReadOnlyList<string> ParseCsvLine(string line)
        {
            var values = new List<string>();
            var value = new StringBuilder();
            var inQuotes = false;

            for (var i = 0; i < line.Length; i++)
            {
                var current = line[i];

                if (current == '"')
                {
                    if (inQuotes && i + 1 < line.Length && line[i + 1] == '"')
                    {
                        value.Append('"');
                        i++;
                    }
                    else
                    {
                        inQuotes = !inQuotes;
                    }

                    continue;
                }

                if (current == ',' && !inQuotes)
                {
                    values.Add(value.ToString());
                    value.Clear();
                    continue;
                }

                value.Append(current);
            }

            values.Add(value.ToString());

            return values;
        }

        private sealed record TransactionExtractFileName(
            string AccountNumber,
            DateTime FromDate,
            DateTime ToDate);
    }
}
