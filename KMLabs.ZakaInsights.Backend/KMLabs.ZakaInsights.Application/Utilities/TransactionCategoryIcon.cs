namespace KMLabs.ZakaInsights.Application.Utilities
{
    /// <summary>
    /// Validates artwork identifiers shared by bank and custom transaction categories.
    /// </summary>
    internal static class TransactionCategoryIcon
    {
        /// <summary>Accepts null or a lowercase, hyphen-separated artwork identifier.</summary>
        /// <exception cref="InvalidOperationException">The identifier is not valid.</exception>
        public static string? Validate(string? icon)
        {
            if (icon == null)
            {
                return null;
            }

            if (icon.Length is < 1 or > 64 ||
                !char.IsAsciiLetterLower(icon[0]) ||
                icon[^1] == '-' ||
                icon.Contains("--", StringComparison.Ordinal) ||
                icon.Any(character => !char.IsAsciiLetterLower(character) && !char.IsAsciiDigit(character) && character != '-'))
            {
                throw new InvalidOperationException("The category icon is invalid.");
            }

            return icon;
        }
    }
}
