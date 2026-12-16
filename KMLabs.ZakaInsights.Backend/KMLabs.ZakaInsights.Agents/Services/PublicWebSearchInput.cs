using System.Text.RegularExpressions;

namespace KMLabs.ZakaInsights.Agents.Services;

/// <summary>Accepts short, explicitly public search queries without account records, identifiers or attachments.</summary>
internal static class PublicWebSearchInput
{
    internal const string Command = "/web";

    private static readonly Regex WordsOnly = new(
        @"\A[\p{L}\p{M}\p{N} .,!?'’–-]+\z",
        RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);
    private static readonly Regex PrivateTerms = new(
        @"\b(?:my|mine|i|me|our|ours|we|user|customer|transaction|transactions|payslip|payslips|account\s*(?:id|number|balance)|card\s*(?:number|pin)|statement|statements|salary\s*slip|password|passcode|otp|secret|credential|token|api\s*key|identity\s*number|id\s*number|iban|swift\s*code|personal\s*data|email|phone\s*number|address)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);
    private static readonly Regex DomainLike = new(@"\b[\p{L}\p{N}-]+\.[\p{L}]{2,}\b",
        RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);
    private static readonly Regex Numbers = new(@"[\p{N}]+", RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);

    internal static bool IsRequested(string message)
    {
        var clean = message.TrimStart();
        return clean.Equals(Command, StringComparison.OrdinalIgnoreCase) ||
            clean.Length > Command.Length && clean.StartsWith(Command, StringComparison.OrdinalIgnoreCase) &&
            char.IsWhiteSpace(clean[Command.Length]);
    }

    internal static string? Extract(string message, bool hasAttachments)
    {
        if (hasAttachments || !IsRequested(message))
        {
            return null;
        }

        var query = message.TrimStart()[Command.Length..].Trim().Normalize();
        if (query.Length is < 4 or > 180 || !WordsOnly.IsMatch(query) || PrivateTerms.IsMatch(query) || DomainLike.IsMatch(query) ||
            !query.Any(char.IsLetter) || query.Contains('\n') || query.Contains('\r'))
        {
            return null;
        }

        // Permit a year, not a copied identifier, monetary amount, or numeric statement row.
        var digits = Numbers.Matches(query);
        return digits.Count <= 1 && (digits.Count == 0 ||
            digits[0].Length == 4 && int.TryParse(digits[0].Value, out var year) && year is >= 1900 and <= 2100)
            ? query : null;
    }
}
