using KMLabs.ZakaInsights.StatementsImporter.Core.Models;

namespace KMLabs.ZakaInsights.StatementsImporter.Banks.Capitec.Reader
{
    public interface ICapitecPdfReader
    {
        List<PdfWord> Read(Stream stream);
    }
}
