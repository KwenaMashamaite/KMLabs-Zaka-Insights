namespace KMLabs.ZakaInsights.DocumentsImporter.Statements.Core.Models
{
    public sealed class StatementDateRange
    {
        public StatementDateRange(DateTime fromDate, DateTime toDate)
        {
            FromDate = fromDate.Date;
            ToDate = toDate.Date;
        }

        public DateTime FromDate { get; }
        public DateTime ToDate { get; }
    }
}
