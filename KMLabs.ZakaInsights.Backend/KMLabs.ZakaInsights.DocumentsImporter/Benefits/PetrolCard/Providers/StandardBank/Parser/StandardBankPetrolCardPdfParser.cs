using System.Globalization;
using System.Text.RegularExpressions;
using KMLabs.ZakaInsights.DocumentsImporter.Benefits.Core.Exceptions;
using KMLabs.ZakaInsights.DocumentsImporter.Benefits.PetrolCard.Providers.StandardBank.Models;

namespace KMLabs.ZakaInsights.DocumentsImporter.Benefits.PetrolCard.Providers.StandardBank.Parser;

/// <summary>
/// Parses Standard Bank Fleet Management vehicle transaction reports.
/// </summary>
internal sealed partial class StandardBankPetrolCardPdfParser : IStandardBankPetrolCardPdfParser
{
    private const decimal ReconciliationTolerance = 0.01m;

    /// <inheritdoc />
    public StandardBankPetrolCardImport Parse(StandardBankPetrolCardPdfExtract extract)
    {
        ValidateOfficialStatement(extract);

        var reportMonth = ExtractRequiredValue(
            extract.Lines,
            ReportMonthRegex(),
            "statement month");
        var statementMonth = ParseStatementMonth(reportMonth);
        var totals = ExtractTransactionTotals(extract.Lines);
        var transactions = extract.Transactions
            .Select(ParseTransaction)
            .ToList();

        if (transactions.Count == 0)
        {
            throw new BenefitImportValidationException(
                "The Standard Bank petrol-card statement does not contain any transaction rows.");
        }

        ReconcileTransactions(transactions, totals.TotalAmount);

        var kilometresCovered = ExtractRequiredInt(extract.Lines, LimitedKilometresRegex(), "kilometres covered");
        var litresFuelled = ExtractRequiredDecimal(extract.Lines, LimitedLitresRegex(), "litres fuelled");

        if (kilometresCovered != totals.KilometresCovered ||
            Math.Abs(litresFuelled - totals.LitresFuelled) > ReconciliationTolerance)
        {
            throw new BenefitImportValidationException(
                "The Standard Bank petrol-card usage values do not reconcile with the provider totals.");
        }

        return new StandardBankPetrolCardImport
        {
            StatementMonth = statementMonth,
            CompanyName = ExtractRequiredValue(extract.Lines, CompanyNameRegex(), "company name"),
            TotalAmount = totals.TotalAmount,
            Vehicle = new StandardBankPetrolCardVehicleImport
            {
                VehicleDescription = ExtractRequiredValue(extract.Lines, VehicleRegex(), "vehicle"),
                RegistrationNumber = ExtractRequiredValue(extract.Lines, RegistrationRegex(), "registration number"),
                OpeningOdometer = ExtractRequiredInt(extract.Lines, OpeningOdometerRegex(), "opening odometer"),
                ClosingOdometer = ExtractRequiredInt(extract.Lines, ClosingOdometerRegex(), "closing odometer"),
                DistanceTravelledKilometres = ExtractRequiredInt(extract.Lines, DistanceTravelledRegex(), "distance travelled"),
                TankCapacityLitres = ExtractRequiredDecimal(extract.Lines, TankCapacityRegex(), "tank capacity"),
                FuelType = ExtractRequiredValue(extract.Lines, FuelTypeRegex(), "fuel type")
            },
            Usage = new StandardBankPetrolCardUsageImport
            {
                KilometresCovered = kilometresCovered,
                LitresFuelled = litresFuelled,
                AverageLitresPer100Kilometres = totals.AverageLitresPer100Kilometres,
                AverageKilometresPerLitre = totals.AverageKilometresPerLitre
            },
            Transactions = transactions
        };
    }

    private static void ValidateOfficialStatement(StandardBankPetrolCardPdfExtract extract)
    {
        var text = string.Join(" ", extract.Lines);
        var hasTransactionHeader = extract.Lines.Any(line =>
            ContainsAll(line, "Date", "Time", "Description", "Merchant", "Litres", "Total", "Warnings"));

        if (!ContainsAll(
                text,
                "Fleet Management",
                "Vehicle Transaction Report:",
                "Registration No:",
                "Purchases Summary") ||
            !hasTransactionHeader)
        {
            throw new BenefitImportValidationException(
                "The uploaded PDF does not match the expected official Standard Bank petrol-card statement format.");
        }
    }

    private static StandardBankPetrolCardTransactionImport ParseTransaction(
        StandardBankPetrolCardPdfTransactionRow row)
    {
        if (!DateTime.TryParseExact(
                row.Date,
                "yyyy/MM/dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var parsedDate))
        {
            throw new BenefitImportValidationException(
                $"The Standard Bank petrol-card statement contains an invalid transaction date '{row.Date}'.");
        }

        if (string.IsNullOrWhiteSpace(row.Description))
        {
            throw new BenefitImportValidationException(
                $"The Standard Bank petrol-card transaction on '{row.Date}' is missing its description.");
        }

        return new StandardBankPetrolCardTransactionImport
        {
            TransactionDate = DateTime.SpecifyKind(parsedDate, DateTimeKind.Utc),
            TransactionTime = ParseOptionalTime(row.Time),
            Description = NormalizeText(row.Description)!,
            Merchant = NormalizeText(row.Merchant),
            Town = NormalizeText(row.Town),
            OilCompany = NormalizeText(row.OilCompany),
            Odometer = ParseOptionalInt(row.Odometer, "odometer", row.Date),
            DistanceKilometres = ParseOptionalInt(row.DistanceKilometres, "distance", row.Date),
            Litres = ParseOptionalDecimal(row.Litres, "litres", row.Date),
            TotalAmount = ParseRequiredDecimal(row.TotalAmount, "total", row.Date),
            VatInclusiveAmount = ParseOptionalDecimal(row.VatInclusiveAmount, "VAT-inclusive amount", row.Date),
            InterestAmount = ParseOptionalDecimal(row.InterestAmount, "interest", row.Date),
            CostPerLitre = ParseOptionalDecimal(row.CostPerLitre, "cost per litre", row.Date),
            LitresPer100Kilometres = ParseOptionalDecimal(
                row.LitresPer100Kilometres,
                "litres per 100 kilometres",
                row.Date),
            KilometresPerLitre = ParseOptionalDecimal(
                row.KilometresPerLitre,
                "kilometres per litre",
                row.Date)
        };
    }

    private static TransactionTotals ExtractTransactionTotals(IEnumerable<string> lines)
    {
        var line = lines.FirstOrDefault(value => value.Contains("Totals:", StringComparison.OrdinalIgnoreCase));
        if (line == null)
        {
            throw new BenefitImportValidationException(
                "The Standard Bank petrol-card statement is missing the transaction totals row.");
        }

        var totalsText = line[(line.IndexOf("Totals:", StringComparison.OrdinalIgnoreCase) + "Totals:".Length)..];
        var values = AmountRegex()
            .Matches(totalsText)
            .Select(match => ParseDecimal(match.Value))
            .ToList();

        if (values.Count < 8)
        {
            throw new BenefitImportValidationException(
                "The Standard Bank petrol-card transaction totals row is incomplete.");
        }

        return new TransactionTotals(
            Convert.ToInt32(values[0]),
            values[1],
            values[2],
            values[6],
            values[7]);
    }

    private static void ReconcileTransactions(
        IEnumerable<StandardBankPetrolCardTransactionImport> transactions,
        decimal statementTotal)
    {
        var transactionTotal = transactions.Sum(transaction => transaction.TotalAmount);
        if (Math.Abs(transactionTotal - statementTotal) > ReconciliationTolerance)
        {
            throw new BenefitImportValidationException(
                "The Standard Bank petrol-card transaction rows do not reconcile with the provider statement total.");
        }
    }

    private static DateTime ParseStatementMonth(string value)
    {
        if (!DateTime.TryParseExact(
                value,
                "yyyyMM",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var parsed))
        {
            throw new BenefitImportValidationException(
                $"The Standard Bank petrol-card statement contains an invalid statement month '{value}'.");
        }

        return DateTime.SpecifyKind(new DateTime(parsed.Year, parsed.Month, 1), DateTimeKind.Utc);
    }

    private static TimeSpan? ParseOptionalTime(string? value)
    {
        return TimeSpan.TryParseExact(
            value,
            @"hh\:mm",
            CultureInfo.InvariantCulture,
            out var parsed)
                ? parsed
                : null;
    }

    private static int ExtractRequiredInt(
        IEnumerable<string> lines,
        Regex regex,
        string fieldName)
    {
        var value = ExtractRequiredValue(lines, regex, fieldName);
        if (!int.TryParse(RemoveSpaces(value), NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed))
        {
            throw MissingOrInvalidField(fieldName);
        }

        return parsed;
    }

    private static decimal ExtractRequiredDecimal(
        IEnumerable<string> lines,
        Regex regex,
        string fieldName)
    {
        var value = ExtractRequiredValue(lines, regex, fieldName);
        if (!TryParseDecimal(value, out var parsed))
        {
            throw MissingOrInvalidField(fieldName);
        }

        return parsed;
    }

    private static string ExtractRequiredValue(
        IEnumerable<string> lines,
        Regex regex,
        string fieldName)
    {
        foreach (var line in lines)
        {
            var match = regex.Match(line);
            if (match.Success)
            {
                var value = NormalizeText(match.Groups["value"].Value);
                if (!string.IsNullOrWhiteSpace(value))
                {
                    return value;
                }
            }
        }

        throw MissingOrInvalidField(fieldName);
    }

    private static int? ParseOptionalInt(string? value, string fieldName, string date)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        if (!int.TryParse(RemoveSpaces(value), NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed))
        {
            throw InvalidTransactionField(fieldName, date);
        }

        return parsed;
    }

    private static decimal ParseRequiredDecimal(string value, string fieldName, string date)
    {
        if (!TryParseDecimal(value, out var parsed))
        {
            throw InvalidTransactionField(fieldName, date);
        }

        return parsed;
    }

    private static decimal? ParseOptionalDecimal(string? value, string fieldName, string date)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        if (!TryParseDecimal(value, out var parsed))
        {
            throw InvalidTransactionField(fieldName, date);
        }

        return parsed;
    }

    private static decimal ParseDecimal(string value)
    {
        if (!TryParseDecimal(value, out var parsed))
        {
            throw new BenefitImportValidationException(
                $"The Standard Bank petrol-card statement contains an invalid amount '{value}'.");
        }

        return parsed;
    }

    private static bool TryParseDecimal(string? value, out decimal parsed)
    {
        return decimal.TryParse(
            RemoveSpaces(value ?? string.Empty),
            NumberStyles.Number | NumberStyles.AllowLeadingSign,
            CultureInfo.InvariantCulture,
            out parsed);
    }

    private static string? NormalizeText(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return WhitespaceRegex().Replace(value, " ").Trim();
    }

    private static string RemoveSpaces(string value)
    {
        return value.Replace(" ", string.Empty, StringComparison.Ordinal)
            .Replace("\u00A0", string.Empty, StringComparison.Ordinal);
    }

    private static bool ContainsAll(string value, params string[] expected)
    {
        return expected.All(item => value.Contains(item, StringComparison.OrdinalIgnoreCase));
    }

    private static BenefitImportValidationException MissingOrInvalidField(string fieldName)
    {
        return new BenefitImportValidationException(
            $"The Standard Bank petrol-card statement is missing a valid {fieldName}.");
    }

    private static BenefitImportValidationException InvalidTransactionField(string fieldName, string date)
    {
        return new BenefitImportValidationException(
            $"The Standard Bank petrol-card transaction on '{date}' contains an invalid {fieldName}.");
    }

    [GeneratedRegex(@"Vehicle Transaction Report:\s*(?<value>\d{6})", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ReportMonthRegex();

    [GeneratedRegex(@"Registration No:\s*(?<value>[A-Z0-9]+)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex RegistrationRegex();

    [GeneratedRegex(@"Vehicle:\s*(?<value>.+?)\s+e-Tag\s+No\s*\.", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex VehicleRegex();

    [GeneratedRegex(@"Name:\s*(?<value>.+?)\s+Next Service:", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex CompanyNameRegex();

    [GeneratedRegex(@"Open Odo:\s*(?<value>\d+)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex OpeningOdometerRegex();

    [GeneratedRegex(@"Close Odo\s*:?[ ]*(?<value>\d+)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ClosingOdometerRegex();

    [GeneratedRegex(@"^Kms:\s*(?<value>\d+)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex DistanceTravelledRegex();

    [GeneratedRegex(@"Tank Capacity:\s*(?<value>\d+(?:\.\d+)?)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex TankCapacityRegex();

    [GeneratedRegex(@"Type of Fuel:\s*(?<value>[^\s]+)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex FuelTypeRegex();

    [GeneratedRegex(@"Ltd Kms:\s*(?<value>\d+)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex LimitedKilometresRegex();

    [GeneratedRegex(@"Ltd Ltrs:\s*(?<value>\d+(?:\.\d+)?)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex LimitedLitresRegex();

    [GeneratedRegex(@"-?(?:\d{1,3}(?: \d{3})+|\d+)\.\d{2}", RegexOptions.CultureInvariant)]
    private static partial Regex AmountRegex();

    [GeneratedRegex(@"\s+", RegexOptions.CultureInvariant)]
    private static partial Regex WhitespaceRegex();

    private sealed record TransactionTotals(
        int KilometresCovered,
        decimal LitresFuelled,
        decimal TotalAmount,
        decimal AverageLitresPer100Kilometres,
        decimal AverageKilometresPerLitre);
}
