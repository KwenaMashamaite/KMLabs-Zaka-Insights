using KMLabs.ZakaInsights.DocumentsImporter.Statements.Banks.Capitec.Models.Pdf;
using KMLabs.ZakaInsights.DocumentsImporter.Statements.Core.Models;

namespace KMLabs.ZakaInsights.DocumentsImporter.Statements.Banks.Capitec.Parser
{
    public interface ICapitecPdfParser
    {
        Statement Parse(List<List<PdfWord>> rows);
    }
}
