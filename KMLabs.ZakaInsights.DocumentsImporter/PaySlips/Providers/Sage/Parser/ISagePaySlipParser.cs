using KMLabs.ZakaInsights.DocumentsImporter.PaySlips.Core.Models;
using KMLabs.ZakaInsights.DocumentsImporter.PaySlips.Providers.Sage.Models;

namespace KMLabs.ZakaInsights.DocumentsImporter.PaySlips.Providers.Sage.Parser
{
    /// <summary>
    /// Parses Sage payslip rows.
    /// </summary>
    internal interface ISagePaySlipParser
    {
        /// <summary>
        /// Parses the supplied Sage payslip rows.
        /// </summary>
        /// <param name="rows">The payslip rows.</param>
        /// <returns>The parsed payslip import model.</returns>
        PaySlipImport Parse(IReadOnlyList<SagePaySlipRow> rows);
    }
}
