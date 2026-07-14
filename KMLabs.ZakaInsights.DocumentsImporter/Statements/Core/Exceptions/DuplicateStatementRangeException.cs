using KMLabs.ZakaInsights.DocumentsImporter.Statements.Core.Models;

namespace KMLabs.ZakaInsights.DocumentsImporter.Statements.Core.Exceptions
{
    public class DuplicateStatementRangeException : Exception
    {
        public DuplicateStatementRangeException(
            string message,
            IReadOnlyList<StatementDateRange> suggestedRanges)
            : base(message)
        {
            SuggestedRanges = suggestedRanges;
        }

        public IReadOnlyList<StatementDateRange> SuggestedRanges { get; }
    }
}
