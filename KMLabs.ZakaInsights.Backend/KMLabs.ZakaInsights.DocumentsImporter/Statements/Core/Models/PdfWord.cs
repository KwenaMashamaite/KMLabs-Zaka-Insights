namespace KMLabs.ZakaInsights.DocumentsImporter.Statements.Core.Models
{
    public class PdfWord
    {
        public string Text { get; set; } = null!;
        public int PageNumber { get; set; }
        public double PageHeight { get; set; }
        public double X { get; set; }
        public double Right { get; set; }
        public double Y { get; set; }
    }
}
