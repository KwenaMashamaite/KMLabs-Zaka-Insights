using System.Text.RegularExpressions;
using KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Entities;
using KMLabs.ZakaInsights.DocumentsImporter.Statements.Banks.Discovery.Models.Csv;
using PdfTransaction = KMLabs.ZakaInsights.DocumentsImporter.Statements.Banks.Discovery.Models.Pdf.Models.Transaction;

namespace KMLabs.ZakaInsights.DocumentsImporter.Statements.Banks.Discovery.Importers
{
    internal static class DiscoveryTransactionDuplicateKey
    {
        public static DiscoveryTransactionImportKey Create(DiscoveryTransaction transaction)
        {
            return Create(
                transaction.Date,
                transaction.Type,
                transaction.Details,
                transaction.Amount,
                transaction.IsCredit);
        }

        public static DiscoveryTransactionImportKey Create(PdfTransaction transaction)
        {
            return Create(
                transaction.Date,
                transaction.Type,
                transaction.Details,
                transaction.Amount,
                transaction.IsCredit);
        }

        public static DiscoveryTransactionImportKey Create(DiscoveryCsvTransaction transaction)
        {
            return Create(
                transaction.Date,
                transaction.Type,
                transaction.Details,
                transaction.Amount,
                transaction.IsCredit);
        }

        public static DiscoveryTransactionImportKey Create(
            DateTime date,
            string type,
            string? details,
            decimal amount,
            bool isCredit)
        {
            var normalizedType = NormalizeType(type);

            return new DiscoveryTransactionImportKey(
                AsUtcDate(date).Date,
                normalizedType,
                NormalizeDetails(normalizedType, details),
                amount,
                isCredit);
        }

        private static string NormalizeType(string type)
        {
            var normalized = NormalizeText(type);

            return normalized switch
            {
                "CARD ON FILE" or "PENDING" or "POS PURCHASE" => "CARD PURCHASE",
                "PAYSHAP PAYMENT" or "RPP PAYSHAP" => "PAYSHAP PAYMENT",
                _ => normalized
            };
        }

        private static string NormalizeDetails(string normalizedType, string? details)
        {
            var normalized = NormalizeText(details);

            if (normalizedType == "TRANSFER")
            {
                return ExtractTrailingReference(normalized);
            }

            if ((normalizedType == "REWARD" || normalizedType == "ADJUSTMENT") &&
                (normalized.Contains("DYNAMIC INTEREST CASHBACK", StringComparison.OrdinalIgnoreCase) ||
                 normalized == "0.25%"))
            {
                return "DYNAMIC INTEREST CASHBACK";
            }

            return normalized
                .Replace("DL NEW ", "DL ", StringComparison.OrdinalIgnoreCase)
                .Trim();
        }

        private static string ExtractTrailingReference(string details)
        {
            var match = Regex.Match(details, @"(?<reference>[A-Z0-9]+)$", RegexOptions.IgnoreCase);

            return match.Success
                ? match.Groups["reference"].Value.ToUpperInvariant()
                : details;
        }

        private static string NormalizeText(string? value)
        {
            return string.IsNullOrWhiteSpace(value)
                ? string.Empty
                : Regex.Replace(value.Trim(), @"\s+", " ").ToUpperInvariant();
        }

        private static DateTime AsUtcDate(DateTime date)
        {
            return DateTime.SpecifyKind(date.Date, DateTimeKind.Utc);
        }
    }

    internal readonly record struct DiscoveryTransactionImportKey(
        DateTime Date,
        string Type,
        string Details,
        decimal Amount,
        bool IsCredit);
}
