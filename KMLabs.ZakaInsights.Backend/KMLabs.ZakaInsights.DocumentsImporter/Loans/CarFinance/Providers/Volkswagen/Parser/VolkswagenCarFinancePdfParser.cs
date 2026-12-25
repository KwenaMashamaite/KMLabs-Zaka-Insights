using System.Globalization;
using System.Text.RegularExpressions;
using KMLabs.ZakaInsights.DocumentsImporter.Loans.CarFinance.Models;
using KMLabs.ZakaInsights.DocumentsImporter.Statements.Core.Exceptions;

namespace KMLabs.ZakaInsights.DocumentsImporter.Loans.CarFinance.Providers.Volkswagen.Parser;

/// <summary>Parses the instalment-sale agreement and statement activity without retaining contact or payment-instruction text.</summary>
internal sealed class VolkswagenCarFinancePdfParser
{
    private const string DatePattern = @"\d{4}/\d{2}/\d{2}";
    private const string AmountPattern = @"(?:R\s*)?[\d,]+\.\d{2}";
    private static readonly TimeSpan RegexTimeout = TimeSpan.FromSeconds(1);

    /// <summary>Extracts agreement terms, capital balances and statement transactions from provider text rows.</summary>
    /// <param name="rows">The visually ordered rows extracted from the provider PDF.</param>
    /// <returns>The strongly typed finance statement and its provider-reported activity.</returns>
    /// <exception cref="ArgumentNullException">The row collection is null.</exception>
    /// <exception cref="StatementImportValidationException">The provider statement is not recognised, contains inconsistent data or is missing required fields.</exception>
    public CarFinanceStatementImport Parse(IReadOnlyList<string> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);
        var text = string.Join("\n", rows.Select(Normalize));
        if (!text.Contains("Volkswagen Financial Services South Africa", StringComparison.OrdinalIgnoreCase) ||
            !text.Contains("Instalment Sale", StringComparison.OrdinalIgnoreCase))
        {
            throw Invalid("This file is not a supported Volkswagen Financial Services instalment-sale statement.");
        }

        var firstPeriod = Match(text, $@"Statement\s+Period\s*:\s*(?<from>{DatePattern})\s*[-–]\s*(?<to>{DatePattern})", "statement period");
        var from = Date(firstPeriod.Groups["from"].Value);
        var to = Date(firstPeriod.Groups["to"].Value);
        if (from > to)
        {
            throw Invalid("The statement period is invalid.");
        }

        var heading = text[..firstPeriod.Index];
        var account = Value(heading, "Account Number", @"[A-Za-z0-9-]{4,64}");
        var issueDate = Date(Value(heading, "Date", DatePattern));
        var invoice = Value(heading, "TAX Invoice Number", @"[A-Za-z0-9-]{1,64}");
        var agreementEnd = text.IndexOf("Summary of Transactions for Statement Period", StringComparison.OrdinalIgnoreCase);
        var agreementStart = text.IndexOf("Agreement Detail", StringComparison.OrdinalIgnoreCase);
        var instalmentStart = text.IndexOf("Instalment Details", StringComparison.OrdinalIgnoreCase);
        if (agreementStart < 0 || agreementEnd <= agreementStart || instalmentStart <= agreementEnd)
        {
            throw Invalid("Required agreement and instalment sections could not be found.");
        }

        var agreement = text[agreementStart..agreementEnd];
        var summary = text[agreementEnd..instalmentStart];
        var instalment = text[instalmentStart..];
        if (!string.Equals(Value(agreement, "Account Number", @"[A-Za-z0-9-]{4,64}"), account, StringComparison.Ordinal))
        {
            throw Invalid("The statement and agreement account references do not match.");
        }

        var original = Money(agreement, "Original Capital Balance");
        var outstanding = Money(agreement, "Outstanding Capital Balance");
        var contract = Money(agreement, "Actual Contract Balance");
        var commenced = Date(Value(agreement, "Date Commenced", DatePattern));
        var expiry = Date(Value(agreement, "Expiry Date", DatePattern));
        var term = Number(agreement, "Original Term (Months)");
        var remaining = Number(agreement, "No of Remaining Instalments");
        if (commenced > expiry || term <= 0 || remaining < 0 || remaining > term)
        {
            throw Invalid("The agreement dates or instalment term are invalid.");
        }

        var registration = OptionalValue(agreement, "Registration Number", @"[^\r\n]+");
        if (registration?.Equals("TBA", StringComparison.OrdinalIgnoreCase) == true)
        {
            registration = null;
        }

        var opening = Boundary(text, "BALANCE BROUGHT FORWARD", from);
        var closing = Boundary(text, "BALANCE CARRIED FORWARD", to);
        if (closing != outstanding)
        {
            throw Invalid("The reported closing capital balance does not match the agreement summary.");
        }

        var transactions = ReadTransactions(rows, from, to);
        return new CarFinanceStatementImport(account, invoice, Value(agreement, "Goods Description", @"[^\r\n]+"), registration,
            issueDate, from, to, commenced, expiry, term, remaining, original, outstanding, contract,
            Money(agreement, "Instalment Amount"), Value(agreement, "Frequency of Instalment", @"[A-Za-z]+"),
            Money(agreement, "Balloon / Residual"), Money(agreement, "Advance Amount"), Money(agreement, "Arrear Amount"),
            Date(Value(instalment, "Instalment Due Date", DatePattern)), Money(instalment, "Instalment Due Amount"),
            Money(instalment, "Amount Due"), Money(summary, "Payments Received"), Money(summary, "Interest"),
            Money(summary, "Fees Levied"), opening, transactions);
    }

    private static IReadOnlyList<CarFinanceTransactionImport> ReadTransactions(IReadOnlyList<string> rows, DateTime from, DateTime to)
    {
        var transactions = new List<CarFinanceTransactionImport>();
        var started = false;
        var ended = false;
        foreach (var raw in rows)
        {
            var row = Normalize(raw);
            if (row.StartsWith("BALANCE BROUGHT FORWARD", StringComparison.OrdinalIgnoreCase))
            {
                started = true;
                continue;
            }

            if (!started)
            {
                continue;
            }

            if (row.StartsWith("BALANCE CARRIED FORWARD", StringComparison.OrdinalIgnoreCase))
            {
                ended = true;
                break;
            }

            if (string.IsNullOrWhiteSpace(row) || !Regex.IsMatch(row, DatePattern, RegexOptions.None, RegexTimeout))
            {
                continue;
            }

            // Continuation-page statement headers must not be treated as financial transactions.
            if (row.StartsWith("TAX Invoice", StringComparison.OrdinalIgnoreCase) ||
                row.StartsWith("Statement Period", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var match = Match(row, $@"^(?<description>.+?)\s+(?<date>{DatePattern})\s+(?<amount>{AmountPattern})\s*(?<direction>DR|CR)\s+(?<balance>{AmountPattern})\s*(?<balanceDirection>DR|CR)$", "transaction row");
            var date = Date(match.Groups["date"].Value);
            if (date < from || date > to)
            {
                throw Invalid("A transaction date is outside the reported period.");
            }

            var balance = ParseAmount(match.Groups["balance"].Value);
            if (match.Groups["balanceDirection"].Value.Equals("CR", StringComparison.OrdinalIgnoreCase))
            {
                balance = -balance;
            }

            transactions.Add(new CarFinanceTransactionImport(date, match.Groups["description"].Value.Trim(),
                ParseAmount(match.Groups["amount"].Value), match.Groups["direction"].Value.Equals("CR", StringComparison.OrdinalIgnoreCase), balance));
        }

        if (!started || !ended)
        {
            throw Invalid("The statement transaction section is incomplete.");
        }

        return transactions;
    }

    private static decimal Boundary(string text, string label, DateTime date)
    {
        var match = Match(text, $@"{Regex.Escape(label)}\s+(?<date>{DatePattern})\s+(?<amount>{AmountPattern})\s*(?<direction>DR|CR)", label);
        if (Date(match.Groups["date"].Value) != date)
        {
            throw Invalid("A statement balance date does not match its period.");
        }

        var value = ParseAmount(match.Groups["amount"].Value);
        return match.Groups["direction"].Value.Equals("CR", StringComparison.OrdinalIgnoreCase) ? -value : value;
    }

    private static string Normalize(string value)
    {
        return Regex.Replace(value.Trim(), @"[^\S\n]+", " ", RegexOptions.None, RegexTimeout);
    }

    private static string? OptionalValue(string text, string label, string valuePattern)
    {
        // Match the complete label, not e.g. Old Account Number or Instalment Due Amount.
        var pattern = $@"(?<![\w])(?<!Old ){Regex.Escape(label).Replace("\\ ", "\\s+")}\s*:\s*(?<value>{valuePattern})";
        var match = Regex.Match(text, pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, RegexTimeout);
        return match.Success ? match.Groups["value"].Value.Trim() : null;
    }

    private static string Value(string text, string label, string valuePattern)
    {
        return OptionalValue(text, label, valuePattern) ?? throw Invalid($"Required statement field '{label}' could not be read.");
    }

    private static decimal Money(string text, string label)
    {
        return ParseAmount(Value(text, label, AmountPattern));
    }

    private static decimal ParseAmount(string value)
    {
        if (!decimal.TryParse(value.Replace("R", "", StringComparison.OrdinalIgnoreCase).Replace(",", "").Trim(),
            NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var amount))
        {
            throw Invalid("A reported monetary amount could not be read.");
        }

        return amount;
    }

    private static int Number(string text, string label)
    {
        if (!int.TryParse(Value(text, label, @"\d+"), NumberStyles.None, CultureInfo.InvariantCulture, out var number))
        {
            throw Invalid($"Required statement field '{label}' is invalid.");
        }

        return number;
    }

    private static DateTime Date(string value)
    {
        if (!DateTime.TryParseExact(value, "yyyy/MM/dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
        {
            throw Invalid("A statement date could not be read.");
        }

        return DateTime.SpecifyKind(date, DateTimeKind.Utc);
    }

    private static Match Match(string text, string pattern, string field)
    {
        var match = Regex.Match(text, pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, RegexTimeout);
        return match.Success ? match : throw Invalid($"Required statement field '{field}' could not be read.");
    }

    private static StatementImportValidationException Invalid(string message) => new(message);
}
