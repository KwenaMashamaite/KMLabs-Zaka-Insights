using KMLabs.ZakaInsights.DocumentsImporter.Statements.Banks.Discovery.Models.Pdf.Models;

namespace KMLabs.ZakaInsights.DocumentsImporter.Statements.Banks.Discovery.Reader
{
    /// <summary>Extracts Discovery statement text and transaction table cells from a PDF.</summary>
    public interface IDiscoveryPdfReader
    {
        /// <summary>Reads the document, preserving the boundaries of transaction columns and wrapped rows.</summary>
        /// <param name="stream">The readable, decrypted statement PDF.</param>
        /// <returns>Metadata lines and transaction cells in document order.</returns>
        DiscoveryPdfExtract Read(Stream stream);
    }
}
