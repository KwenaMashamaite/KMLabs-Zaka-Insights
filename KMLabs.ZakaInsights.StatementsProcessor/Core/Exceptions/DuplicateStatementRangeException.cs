using KMLabs.ZakaInsights.StatementsImporter.Core.Models;

namespace KMLabs.ZakaInsights.StatementsImporter.Core.Exceptions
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
