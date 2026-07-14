using KMLabs.ZakaInsights.DocumentsImporter.PaySlips.Providers.Sage.Models;

namespace KMLabs.ZakaInsights.DocumentsImporter.PaySlips.Providers.Sage.Reader
{
    /// <summary>
    /// Reads rows from a Sage payslip document.
    /// </summary>
    internal interface ISagePaySlipReader
    {
        /// <summary>
        /// Reads payslip rows from the supplied document stream.
        /// </summary>
        /// <param name="stream">The payslip document content.</param>
        /// <returns>The extracted payslip rows.</returns>
        IReadOnlyList<SagePaySlipRow> ReadRows(Stream stream);
    }
}
