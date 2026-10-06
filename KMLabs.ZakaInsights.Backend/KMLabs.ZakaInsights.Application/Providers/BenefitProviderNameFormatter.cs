using System.Text.RegularExpressions;
using KMLabs.ZakaInsights.DocumentsImporter.Benefits.Core.Enums;

namespace KMLabs.ZakaInsights.Application.Providers;

/// <summary>
/// Formats benefit-provider identifiers for customer-facing contracts.
/// </summary>
internal static partial class BenefitProviderNameFormatter
{
    /// <summary>
    /// Formats a provider identifier as a display name.
    /// </summary>
    /// <param name="provider">The provider to format.</param>
    /// <returns>A provider display name with words separated.</returns>
    internal static string Format(BenefitProvider provider)
    {
        return ProviderWordBoundary().Replace(provider.ToString(), " $1").Trim();
    }

    [GeneratedRegex("([A-Z](?=[a-z])|(?<=[a-z])[A-Z])")]
    private static partial Regex ProviderWordBoundary();
}
