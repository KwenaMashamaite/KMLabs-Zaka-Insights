using KMLabs.ZakaInsights.StatementsImporter.Banks.Capitec.Models.Pdf;
using KMLabs.ZakaInsights.StatementsImporter.Core.Models;

namespace KMLabs.ZakaInsights.StatementsImporter.Banks.Capitec.Parser
{
    public interface ICapitecPdfParser
    {
        Statement Parse(List<List<PdfWord>> rows);
    }
}
